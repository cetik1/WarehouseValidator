using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Warehouse Location Problem Solver");
        Console.WriteLine("=================================");

        string inputFile = args.Length > 0 ? args[0] : "../../../../instances/wlp03.txt";
        Console.WriteLine($"Using input file: {inputFile}");

        var stopwatch = new Stopwatch();
        stopwatch.Start();

        // Load and parse instance
        Console.WriteLine("\nLoading instance...");
        Warehouse_Instance instance = new Warehouse_Instance(inputFile);
        Console.WriteLine($"Instance loaded: {instance.Stores} stores, {instance.Warehouses} warehouses");

        // Deterministic heuristic with local improvement
        Warehouse_Solution solution = SolveWarehouseLocationProblem(instance);
        Console.WriteLine("Total Cost (before improvement): " + solution.TotalCost);
        solution.ImproveSolutionDeterministically();
        Console.WriteLine("Total Cost (after improvement): " + solution.TotalCost);
        SaveSolutionToFile(solution, "deterministic_improved", inputFile);

        // Genetic algorithm for comparison with the heuristic
        // (Comment out this block if you do not want to run the GA)
        GeneticAlgorithm ga = new GeneticAlgorithm();
        Warehouse_Solution bestGA = ga.RunGA(instance, populationSize: 100, generations: 300, mutationRate: 0.3);
        Console.WriteLine("GA Best Cost: " + bestGA.TotalCost);
        SaveSolutionToFile(bestGA, "ga_solution", inputFile);

        // Print instance parameters
        Console.WriteLine("Instance parameters:");
        Console.WriteLine($"- Number of stores: {instance.Stores}");
        Console.WriteLine($"- Number of warehouses: {instance.Warehouses}");
        Console.WriteLine($"- Example warehouse capacity: {instance.GetCapacity(0)}");
        Console.WriteLine($"- Example warehouse fixed cost: {instance.GetFixedCost(0)}");
        Console.WriteLine($"- Example store request: {instance.GetRequest(0)}");

        stopwatch.Stop();
        Console.WriteLine($"\nTotal execution time: {stopwatch.Elapsed.TotalSeconds:F2} seconds");
    }

    static void PrintSolutionDetails(Warehouse_Solution solution)
    {
        int openWarehouses = solution.supply[0].Count(w => solution.supply.Any(s => s[w] > 0));
        double avgWarehouseUtilization = solution.supply[0]
            .Select((w, i) => solution.supply.Sum(s => s[i]))
            .Where(l => l > 0)
            .Average() / solution.instance.GetCapacity(0) * 100;

        Console.WriteLine("\nSolution Details:");
        Console.WriteLine($"- Number of open warehouses: {openWarehouses}");
        Console.WriteLine($"- Average warehouse utilization: {avgWarehouseUtilization:F2}%");
        Console.WriteLine($"- Supply cost: {solution.SupplyCost:F2}");
        Console.WriteLine($"- Opening cost: {solution.OpeningCost}");
        
        // Print store assignments
        Console.WriteLine("\nStore Assignments:");
        for (int s = 0; s < solution.supply.Count; s++)
        {
            var assignments = solution.supply[s]
                .Select((q, w) => new { Warehouse = w, Quantity = q })
                .Where(a => a.Quantity > 0)
                .ToList();

            Console.WriteLine($"Store {s + 1}:");
            foreach (var a in assignments)
            {
                Console.WriteLine($"  - Warehouse {a.Warehouse + 1}: {a.Quantity} units");
            }
        }
    }

    static void SaveSolutionToFile(Warehouse_Solution solution, string suffix, string inputFile)
    {
        Console.WriteLine($"\nSaving solution to file...");
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("[");

        for (int s = 0; s < solution.supply.Count(); s++)
        {
            List<int> row = new List<int>();
            for (int w = 0; w < solution.supply[0].Count(); w++)
            {
                row.Add(solution.supply[s][w]);
            }
            sb.Append("(" + string.Join(",", row) + ")");
            if (s < solution.supply.Count() - 1)
            {
                sb.AppendLine();
            }
        }

        sb.Append("]");

        string projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\.."));
        string folderOutputPath = Path.Combine(projectRoot, "Solutions");
        Directory.CreateDirectory(folderOutputPath);

        string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(inputFile);
        string fileName = fileNameWithoutExtension + "_" + suffix + ".txt";

        string fileFullPath = Path.Combine(folderOutputPath, fileName);
        File.WriteAllText(fileFullPath, sb.ToString());
        Console.WriteLine($"Solution saved to: {fileFullPath}");
    }

    public static Warehouse_Solution SolveWarehouseLocationProblem(Warehouse_Instance instance)
    {
        Warehouse_Solution solution = new Warehouse_Solution(instance);

        var selectedWarehouses = SelectWarehouses(instance);
        var selectedStores = SelectStores(instance);

        AssignStoresToWarehouses(instance, solution, selectedWarehouses, selectedStores);

        return solution;
    }

    static List<int> SelectWarehouses(Warehouse_Instance instance)
    {
        List<int> selectedWarehouses = new List<int>();
        for (int w = 0; w < instance.Warehouses; w++)
        {
            selectedWarehouses.Add(w);
        }
        return selectedWarehouses;
    }

    static List<int> SelectStores(Warehouse_Instance instance)
    {
        List<int> selectedStores = new List<int>();
        for (int s = 0; s < instance.Stores; s++)
        {
            selectedStores.Add(s);
        }
        return selectedStores;
    }

    static void AssignStoresToWarehouses(Warehouse_Instance instance, Warehouse_Solution solution, List<int> selectedWarehouses, List<int> selectedStores)
    {
        foreach (var store in selectedStores)
        {
            int demand = instance.GetRequest(store);

            var sortedWarehouses = Enumerable.Range(0, instance.Warehouses)
                .OrderBy(w => instance.GetSupplyCost(store, w))
                .ToList();

            foreach (var warehouse in sortedWarehouses)
            {
                if (solution.CanAssign(store, warehouse, demand))
                {
                    solution.Assign(store, warehouse, demand);
                    break;
                }
            }
        }
    }
}
