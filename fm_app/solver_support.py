"""Bounded CP-SAT budgets and explicit outcomes shared by both planners."""
MAX_SOLVER_SECONDS = 30


class SolverFailure(ValueError):
    def __init__(self, message, code, status=400, **details):
        super().__init__(message)
        self.status = status
        self.payload = {'error': message, 'code': code, **details}


class SolverTimeout(SolverFailure):
    def __init__(self, seconds):
        retry = seconds < MAX_SOLVER_SECONDS
        message = (f'El cálculo terminó sin encontrar una solución en el tiempo disponible ({seconds} segundos). '
                   'No se demostró que las restricciones sean imposibles. ')
        message += 'Podés reintentar con más tiempo.' if retry else 'Revisá las restricciones o probá un plan más simple.'
        super().__init__(message, 'solver_timeout', 408, time_limit_seconds=seconds,
                         retryable=retry, retry_time_limit_seconds=MAX_SOLVER_SECONDS if retry else None)


def time_budget(params, default):
    seconds = params.get('time_limit_seconds', default)
    if type(seconds) is not int or not 1 <= seconds <= MAX_SOLVER_SECONDS:
        raise ValueError('El tiempo de cálculo debe ser un entero entre 1 y 30 segundos.')
    return seconds


def check_outcome(status, seconds, infeasible_message):
    from ortools.sat.python import cp_model
    if status in (cp_model.OPTIMAL, cp_model.FEASIBLE):
        return
    if status == cp_model.UNKNOWN:
        raise SolverTimeout(seconds)
    if status == cp_model.INFEASIBLE:
        raise SolverFailure(infeasible_message, 'solver_infeasible', retryable=False)
    # MODEL_INVALID is a model construction problem, not a contradiction entered by the user.
    raise SolverFailure('No se pudo preparar el cálculo. Volvé a intentar y reportá el problema si se repite.',
                        'solver_model_invalid', 500, retryable=False)
