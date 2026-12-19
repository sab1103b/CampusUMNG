"""Compatibilidad con el comando anterior. Solo hay una implementación del servidor."""
import sys
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"backend"))
from arrancar import ejecutar

if __name__ == "__main__":
    ejecutar()
