# Warehouse Location Problem — Solver & Validator

C# solver and C++ checker for the **Warehouse Location Problem with Store Incompatibilities (WLP-SI)**.

- **WarehouseLocationSolver** — deterministic heuristic with local search, plus an optional genetic algorithm
- **Validator** — checks feasibility and reports total cost

## Problem

Given warehouses (capacity and fixed opening cost), stores (demand), supply costs, and incompatible store pairs, assign goods from warehouses to stores so that:

```
total cost = supply cost + opening cost
```

Constraints:

- Every store’s demand is fully satisfied
- No warehouse exceeds its capacity
- Incompatible stores are not served by the same warehouse

## Repository layout

```
WarehouseValidator/
├── instances/                 # Benchmark instances (toy.dzn, wlp01–wlp10)
├── validator/
│   └── Validator.cpp          # C++ solution checker
└── WarehouseLocationSolver/
    ├── WarehouseLocationSolver.sln
    └── WarehouseLocationSolver/
        ├── Program.cs
        ├── Warehouse_Instance.cs
        ├── Warehouse_Solution.cs
        ├── GeneticAlgorithm.cs
        └── Solutions/         # Sample solver output
```

## Requirements

| Component | Requirement |
|-----------|-------------|
| Solver    | [.NET 8 SDK](https://dotnet.microsoft.com/download) |
| Validator | A C++17 compiler (`g++` or MSVC) |

## Instance format

Instances use MiniZinc-style `.dzn` / `.txt` files. Example (`instances/toy.dzn`):

```text
Warehouses = 4;
Stores = 10;

Capacity = [100, 40, 60, 60];
FixedCost = [860, 350, 440, 580];
Goods = [12, 17, 5, 13, 20, 20, 17, 19, 11, 20];
SupplyCost = [|27, 66, 44, 55
              |53, 89, 68, 46
              ...|];

Incompatibilities = 3;
IncompatiblePairs = [| 1, 10 | 2, 7 | 8, 9 |];
```

`SupplyCost` is a stores × warehouses matrix. Store indexes in `IncompatiblePairs` are **1-based**.

| File | Warehouses | Stores |
|------|------------|--------|
| `instances/toy.dzn` | 4 | 10 |
| `instances/wlp01.txt` | 50 | 115 |
| `instances/wlp02.txt` | 100 | 253 |
| `instances/wlp03.txt` | 150 | 345 |
| `instances/wlp04.txt` | 200 | 479 |
| `instances/wlp05.txt` | 250 | 601 |
| `instances/wlp06.txt` | 300 | 705 |
| `instances/wlp07.txt` | 400 | 1012 |
| `instances/wlp08.txt` | 500 | 1277 |
| `instances/wlp09.txt` | 600 | 1483 |
| `instances/wlp10.txt` | 700 | 1733 |

## Build & run — Solver

From the repository root:

```bash
dotnet run --project WarehouseLocationSolver/WarehouseLocationSolver -- instances/wlp03.txt
```

On Windows (PowerShell):

```powershell
dotnet run --project WarehouseLocationSolver\WarehouseLocationSolver -- instances\wlp03.txt
```

If no path is given, the solver looks for `instances/wlp03.txt` relative to the process working directory. Always pass the instance path explicitly.

Each run writes two files under `WarehouseLocationSolver/WarehouseLocationSolver/Solutions/`:

| File | Method |
|------|--------|
| `*_deterministic_improved.txt` | Heuristic + local search |
| `*_ga_solution.txt` | Genetic algorithm (population 100, 300 generations, mutation rate 0.3) |

The genetic algorithm is slower on large instances. To skip it, comment out the GA block in `Program.cs`.

## Build & run — Validator

From `validator/`:

```bash
g++ -std=c++17 -O2 -o Validator Validator.cpp
```

```bash
./Validator ../instances/wlp03.txt ../WarehouseLocationSolver/WarehouseLocationSolver/Solutions/wlp03_deterministic_improved.txt
```

On Windows (after building with MSVC or MinGW):

```powershell
.\Validator.exe ..\instances\wlp03.txt ..\WarehouseLocationSolver\WarehouseLocationSolver\Solutions\wlp03_deterministic_improved.txt
```

The validator prints a cost breakdown, any constraint violations, and a summary:

```text
Number of violations: 0
Cost: ... = ... (supply cost) + ... (opening cost)
```

A feasible solution must report **0 violations**.

## Solution file format

The validator accepts two formats:

1. **Matrix** — supply quantities in a 2D array wrapped in `[ ... ]` (one row per store, one column per warehouse). This is the format written by the solver.
2. **List** — assignments as `(store, warehouse, quantity)` tuples wrapped in `{ ... }`. Indexes are **1-based**.

Matrix example (toy instance, 10 stores × 4 warehouses):

```text
[(12,0,0,0)
(0,0,0,17)
...
]
```

## License

This project is provided as-is for academic and research use.
