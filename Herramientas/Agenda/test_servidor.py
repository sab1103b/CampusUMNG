"""Ejecuta las mismas pruebas que la API central desde la carpeta anterior."""
import subprocess
import sys
from pathlib import Path

if __name__ == "__main__":
    raise SystemExit(subprocess.call(
        [sys.executable,"-B","-m","pytest","-q","-p","no:cacheprovider","test_multisede.py"],
        cwd=Path(__file__).resolve().parents[2]/"backend"))
