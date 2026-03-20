# Příklad konfigurace pro práci s base.targets souborem

Příklad `switcher.json` souboru pro projekt, který používá centralizované reference v `base.targets`:

```json
{
  "solution": "MySolution.sln",
  "targetsFile": "./build/base.targets",
  "mappings": {
    "MyPackage": "../../MyPackage/src/MyPackage/MyPackage.csproj",
    "AnotherPackage": [
      "../../OtherProject/src/Project1/Project1.csproj",
      "../../OtherProject/src/Project2/Project2.csproj"
    ]
  },
  "removeProjects": true
}
```

## Jak to funguje

### Struktura base.targets souboru

Váš `base.targets` soubor by měl obsahovat `ItemGroup` s `PackageReference` nebo `ProjectReference`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Project DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <ItemGroup>
    <PackageReference Include="MyPackage" Version="1.0.0" />
    <PackageReference Include="AnotherPackage" Version="2.0.0" />
  </ItemGroup>
</Project>
```

### Příkaz switch-to-projects

Když spustíte `dnt switch-to-projects`:
1. Tool najde všechny `PackageReference` elementy v base.targets souborubez zadané názvy balíčků
2. Nahradí je `ProjectReference` elementy na projekty specifikované v mappings
3. Uloží změnit base.targets soubor
4. Přidá projekty do solution

Příklad výsledku:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Project DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <ItemGroup>
    <ProjectReference Include="../../MyPackage/src/MyPackage/MyPackage.csproj" />
    <ProjectReference Include="../../OtherProject/src/Project1/Project1.csproj" />
    <ProjectReference Include="../../OtherProject/src/Project2/Project2.csproj" />
  </ItemGroup>
</Project>
```

### Příkaz switch-to-packages

Když spustíte `dnt switch-to-packages`:
1. Tool nahradí všechny `ProjectReference` elementy v base.targets zpět na `PackageReference`
2. Použije verzí balíčků ze `restore` sekce v konfiguraci

## Zásady

- `targetsFile` je volitelné - pokud není specifikované, budou upravovány pouze `.csproj` soubory
- Tool automaticky zachová původní line ending souboru (CRLF vs LF)
- XML deklarace je zachován
- Cesta k `targetsFile` je relativní vůči adresáři, kde se nachází `switcher.json` soubor
