@echo off
setlocal
cd /d "%~dp0backend" || goto :error
set "ENTORNO=%LOCALAPPDATA%\CampusConecta\entorno"
set "PYTHON=%ENTORNO%\Scripts\python.exe"
if not exist "%PYTHON%" (
    py -3 -c "import sys; sys.exit(sys.version_info < (3,10))" || goto :error
    py -3 -m venv "%ENTORNO%" || goto :error
)
"%PYTHON%" -c "import fastapi,uvicorn,psycopg" >nul 2>nul
if errorlevel 1 (
    "%PYTHON%" -m pip install -r requirements.txt || goto :error
)
"%PYTHON%" -B arrancar.py
if errorlevel 1 goto :error
exit /b 0
:error
echo No se pudo arrancar. Comprueba Python 3.10+, el comando py y el mensaje anterior.
pause
exit /b 1
