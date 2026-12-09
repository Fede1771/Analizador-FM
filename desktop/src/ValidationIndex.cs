namespace FmGraphicsStudio;

// Owned by the worker during loading, then by the dispatcher during editing.
// Only groups affected by an edit are revisited; duplicates span all batches.
public sealed class ValidationIndex
{
    private sealed class Group
    {
        private GraphicRow? _first;
        private HashSet<GraphicRow>? _many;
        public int Count => _many?.Count ?? (_first is null ? 0 : 1);
        public void Add(GraphicRow row)
        {
            if (_first is null) _first = row;
            else { _many ??= [_first]; _many.Add(row); }
        }
        public void Remove(GraphicRow row)
        {
            if (_many is not null)
            {
                _many.Remove(row);
                if (_many.Count <= 1) { _first = _many.FirstOrDefault(); _many = null; }
            }
            else if (ReferenceEquals(_first, row)) _first = null;
        }
        public void Collect(HashSet<GraphicRow> rows)
        {
            if (_many is not null) rows.UnionWith(_many);
            else if (_first is not null) rows.Add(_first);
        }
    }

    private sealed class State(GraphicRow row)
    {
        public readonly string Source = row.Source;
        public readonly string Target = row.Target;
        public readonly bool Included = row.Included;
        public bool Pending = row.Included ? row.OriginalTarget != row.Target : row.OriginalTarget is not null;
        public readonly string BasicProblem = row.Preset.Entity.Equals("person", StringComparison.OrdinalIgnoreCase) && row.Preset.Suffix.Equals("icon", StringComparison.OrdinalIgnoreCase)
                ? "Los iconos de caras ya no están disponibles" : !MappingEngine.IsValidId(row.ResourceId) ? "Falta un ID válido" : "";
        public Group? SourceGroup;
        public Group? TargetGroup;
        public string Problem = "";
    }

    private readonly Dictionary<GraphicRow, State> _states = [];
    private readonly Dictionary<string, Group> _sources = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Group> _targets = new(StringComparer.OrdinalIgnoreCase);
    public int ExcludedCount { get; private set; }
    public int InvalidCount { get; private set; }
    public int PendingCount { get; private set; }
    public int Count => _states.Count;
    public int LastUpdatedRows { get; private set; }

    public void AddRange(IReadOnlyList<GraphicRow> rows, CancellationToken token = default)
    {
        var touched = new HashSet<Group>();
        var affected = new HashSet<GraphicRow>();
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            var state = Add(row);
            affected.Add(row);
            if (state.SourceGroup is not null) touched.Add(state.SourceGroup);
            if (state.TargetGroup is not null) touched.Add(state.TargetGroup);
        }
        foreach (var group in touched) { token.ThrowIfCancellationRequested(); group.Collect(affected); }
        Recompute(affected, token);
    }

    public void Update(GraphicRow row)
    {
        if (!_states.TryGetValue(row, out var old)) return;
        var affected = new HashSet<GraphicRow> { row };
        old.SourceGroup?.Collect(affected);
        old.TargetGroup?.Collect(affected);
        CountState(old, -1);
        Remove(_sources, old.Source, old.SourceGroup, row);
        Remove(_targets, old.Target, old.TargetGroup, row);
        _states.Remove(row);
        var state = Add(row);
        state.SourceGroup?.Collect(affected);
        state.TargetGroup?.Collect(affected);
        Recompute(affected, default);
    }

    // Saving already walks rows in dispatcher-sized batches. Clear the saved
    // baseline there without rebuilding the duplicate index or touching images.
    public void MarkSaved(GraphicRow row)
    {
        row.OriginalTarget = row.Included ? row.Target : null;
        if (_states.TryGetValue(row, out var state) && state.Pending)
        {
            state.Pending = false;
            PendingCount--;
        }
    }

    private State Add(GraphicRow row)
    {
        var state = new State(row);
        state.Problem = state.BasicProblem;
        _states.Add(row, state);
        if (state.Included)
        {
            state.SourceGroup = Get(_sources, state.Source);
            state.SourceGroup.Add(row);
            if (state.BasicProblem.Length == 0)
            {
                state.TargetGroup = Get(_targets, state.Target);
                state.TargetGroup.Add(row);
            }
        }
        CountState(state, 1);
        return state;
    }

    private static Group Get(Dictionary<string, Group> groups, string key)
    {
        if (!groups.TryGetValue(key, out var group)) groups.Add(key, group = new());
        return group;
    }

    private static void Remove(Dictionary<string, Group> groups, string key, Group? group, GraphicRow row)
    {
        if (group is null) return;
        group.Remove(row);
        if (group.Count == 0) groups.Remove(key);
    }

    private void CountState(State state, int delta)
    {
        if (state.Pending) PendingCount += delta;
        if (!state.Included) ExcludedCount += delta;
        else if (state.Problem.Length > 0) InvalidCount += delta;
    }

    private void Recompute(HashSet<GraphicRow> rows, CancellationToken token)
    {
        LastUpdatedRows = rows.Count;
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            var state = _states[row];
            CountState(state, -1);
            state.Problem = state.Included && state.SourceGroup?.Count > 1 ? "Nombre base duplicado"
                : state.BasicProblem.Length > 0 ? state.BasicProblem
                : state.Included && state.TargetGroup?.Count > 1 ? "Destino duplicado" : "";
            row.Problem = state.Problem;
            CountState(state, 1);
        }
    }
}
