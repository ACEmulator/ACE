@echo on
dotnet test --diag AppVeyor\ACETests-Database.txt --no-build "Source\ACE.Database.Tests" --test-adapter-path:. --logger:Appveyor
rem ACE.DatLoader.Tests is not run: six of its tests read the client's dat files from C:\Turbine\Asheron's Call\, which this build does not have.
rem dotnet test --diag AppVeyor\ACETests-DatLoader.txt --no-build "Source\ACE.DatLoader.Tests" --test-adapter-path:. --logger:Appveyor
dotnet test --diag AppVeyor\ACETests-Networking.txt --no-build "Source\ACE.Networking.Tests" --test-adapter-path:. --logger:Appveyor
dotnet test --diag AppVeyor\ACETests-Adapter.txt --no-build "Source\ACE.Adapter.Tests" --test-adapter-path:. --logger:Appveyor
dotnet test --diag AppVeyor\ACETests-Physics.txt --no-build "Source\ACE.Physics.Tests" --test-adapter-path:. --logger:Appveyor
dotnet test --diag AppVeyor\ACETests-Server.txt --no-build "Source\ACE.Server.Tests" --test-adapter-path:. --logger:Appveyor
