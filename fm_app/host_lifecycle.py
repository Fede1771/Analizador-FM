"""Lifecycle for the native suite; standalone desktop remains supported."""
import ctypes
import os
from pathlib import Path
import threading

from fm_app.storage import atomic_json


def publish_ready(path, port):
    atomic_json(Path(path), {'pid': os.getpid(), 'session': os.environ.get('TOUCHLINE_HOST_SESSION'),
                            'url': f'http://127.0.0.1:{port}/'})


def watch_parent(pid, quit_requested):
    """Use a process handle so PID reuse cannot keep a detached service alive."""
    if os.name != 'nt':
        raise OSError('La ventana integrada requiere Windows.')
    kernel = ctypes.WinDLL('kernel32', use_last_error=True)
    kernel.OpenProcess.argtypes = [ctypes.c_ulong, ctypes.c_int, ctypes.c_ulong]
    kernel.OpenProcess.restype = ctypes.c_void_p
    kernel.WaitForSingleObject.argtypes = [ctypes.c_void_p, ctypes.c_ulong]
    kernel.WaitForSingleObject.restype = ctypes.c_ulong
    kernel.CloseHandle.argtypes = [ctypes.c_void_p]
    handle = kernel.OpenProcess(0x00100000, False, pid)
    if not handle:
        quit_requested.set()
        return

    def monitor():
        try:
            while not quit_requested.is_set():
                if kernel.WaitForSingleObject(handle, 500) != 258:
                    quit_requested.set()
                    break
        finally:
            kernel.CloseHandle(handle)

    threading.Thread(target=monitor, daemon=True, name='TouchlineParent').start()
