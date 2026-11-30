@echo off
title NEXUS STRIKE - Servidor Online
cd /d "%~dp0Server\NexusNetServer\publish"
echo.
echo  ============================================
echo   NEXUS STRIKE - SERVIDOR DE PARTIDA ONLINE
echo  ============================================
echo.
echo  Deixe esta janela aberta enquanto joga.
echo  Porta UDP: 7777
echo.
NexusNetServer.exe
pause
