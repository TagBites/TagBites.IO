dotnet restore ../
dotnet build ../ -c Release --force --no-incremental
TagBites.ChangelogBuilder.exe "../" "../../TagBites.IO-Docs" "ci;build;test;docs;chore;refactor"
