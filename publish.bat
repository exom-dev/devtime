@echo off
echo ==========================================
echo Publishing Normal (Framework-Dependent)...
echo ==========================================

echo Publishing Normal Windows...
dotnet publish -r win-x64 -c Release -f net10.0-windows --self-contained false -o bin\publish\normal\win-x64

echo Publishing Normal Linux...
dotnet publish -r linux-x64 -c Release -f net10.0 --self-contained false -o bin\publish\normal\linux-x64

echo Publishing Normal macOS arm64...
dotnet publish -r osx-arm64 -c Release -f net10.0 --self-contained false -o bin\publish\normal\osx-arm64

echo Publishing Normal macOS x64...
dotnet publish -r osx-x64 -c Release -f net10.0 --self-contained false -o bin\publish\normal\osx-x64

echo ==========================================
echo Publishing Standalone (Self-Contained)...
echo ==========================================

echo Publishing Standalone Windows...
dotnet publish -r win-x64 -c Release -f net10.0-windows --self-contained true -o bin\publish\standalone\win-x64

echo Publishing Standalone Linux...
dotnet publish -r linux-x64 -c Release -f net10.0 --self-contained true -o bin\publish\standalone\linux-x64

echo Publishing Standalone macOS arm64...
dotnet publish -r osx-arm64 -c Release -f net10.0 --self-contained true -o bin\publish\standalone\osx-arm64

echo Publishing Standalone macOS x64...
dotnet publish -r osx-x64 -c Release -f net10.0 --self-contained true -o bin\publish\standalone\osx-x64

echo ==========================================
echo Publish complete!
echo Normal builds:     bin\publish\normal\
echo Standalone builds: bin\publish\standalone\
echo ==========================================
