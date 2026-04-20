@echo off
cd /d C:\HoloLens2Origin_Demo\Assets\Scripts

echo Starting udpliver.py...
python udpliver.py
echo udpliver.py has finished.

echo Starting LIBR.bat...
call LIBR.bat
echo LIBR.bat has finished.

echo Starting model_server.py...
python model_server.py
echo model_server.py has finished.

echo All programs have been executed.
pause
