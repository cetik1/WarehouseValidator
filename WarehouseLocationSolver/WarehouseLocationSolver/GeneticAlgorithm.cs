// GeneticAlgorithm.cs
using System;
using System.Collections.Generic;
using System.Linq;

public class GeneticAlgorithm
{
    private Random rnd = new Random();
    private const double INITIAL_MUTATION_RATE = 0.3;
    private const double MIN_MUTATION_RATE = 0.1;
    private const double MAX_MUTATION_RATE = 0.5;
    private const int ELITE_COUNT = 2;

    public Warehouse_Solution RunGA(Warehouse_Instance instance, int populationSize, int generations, double mutationRate)
    {
        List<Warehouse_Solution> population = InitializePopulation(instance, populationSize);
        double currentMutationRate = mutationRate;
        Warehouse_Solution best = population.OrderByDescending(Fitness).First();
        int generationsWithoutImprovement = 0;

        for (int gen = 0; gen < generations; gen++)
        {
            List<Warehouse_Solution> newPopulation = new();
            
            // Elitism: Keep the best solutions
            var elites = population.OrderByDescending(Fitness).Take(ELITE_COUNT).ToList();
            newPopulation.AddRange(elites);

            while (newPopulation.Count < populationSize)
            {
                var parent1 = TournamentSelection(population, 5); // Increased tournament size
                var parent2 = TournamentSelection(population, 5);
                var child = Crossover(parent1, parent2);
                
                // Adaptive mutation rate
                if (generationsWithoutImprovement > 10)
                {
                    currentMutationRate = Math.Min(currentMutationRate * 1.1, MAX_MUTATION_RATE);
                }
                else
                {
                    currentMutationRate = Math.Max(currentMutationRate * 0.95, MIN_MUTATION_RATE);
                }
                
                child = Mutate(child, currentMutationRate);

                if (IsSolutionValid(child))
                    newPopulation.Add(child);
            }

            population = newPopulation;
            var currentBest = population.OrderByDescending(Fitness).First();
            
            if (Fitness(currentBest) > Fitness(best))
            {
                best = currentBest;
                generationsWithoutImprovement = 0;
            }
            else
            {
                generationsWithoutImprovement++;
            }

            Console.WriteLine($"Generation {gen} – Best Cost: {best.TotalCost:F2}");
        }

        return best;
    }

    private List<Warehouse_Solution> InitializePopulation(Warehouse_Instance instance, int populationSize)
    {
        List<Warehouse_Solution> population = new();
        
        // Add the initial heuristic solution
        var heuristicSolution = Program.SolveWarehouseLocationProblem(instance);
        if (IsSolutionValid(heuristicSolution))
            population.Add(heuristicSolution);
        
        // Create diverse initial population using different strategies
        while (population.Count < populationSize)
        {
            var sol = new Warehouse_Solution(instance);
            
            // Strategy 1: Random assignment
            if (population.Count < populationSize / 3)
            {
                var shuffledStores = Enumerable.Range(0, instance.Stores).OrderBy(_ => rnd.Next()).ToList();
                var shuffledWarehouses = Enumerable.Range(0, instance.Warehouses).OrderBy(_ => rnd.Next()).ToList();
                AssignStoresToWarehouses(instance, sol, shuffledWarehouses, shuffledStores);
            }
            // Strategy 2: Cost-based assignment
            else if (population.Count < 2 * populationSize / 3)
            {
                var stores = Enumerable.Range(0, instance.Stores).ToList();
                var warehouses = Enumerable.Range(0, instance.Warehouses)
                    .OrderBy(w => instance.GetFixedCost(w))
                    .ToList();
                AssignStoresToWarehouses(instance, sol, warehouses, stores);
            }
            // Strategy 3: Capacity-based assignment
            else
            {
                var stores = Enumerable.Range(0, instance.Stores)
                    .OrderByDescending(s => instance.GetRequest(s))
                    .ToList();
                var warehouses = Enumerable.Range(0, instance.Warehouses)
                    .OrderByDescending(w => instance.GetCapacity(w))
                    .ToList();
                AssignStoresToWarehouses(instance, sol, warehouses, stores);
            }

            if (IsSolutionValid(sol))
                population.Add(sol);
        }

        return population;
    }

    private double Fitness(Warehouse_Solution sol)
    {
        double penalty = 0;
        for (int s = 0; s < sol.supply.Count; s++)
        {
            int assigned = sol.supply[s].Sum();
            int required = sol.instance.GetRequest(s);
            if (assigned < required)
                penalty += 1_000_000;
        }
        return -(sol.TotalCost + penalty);
    }

    private bool IsSolutionValid(Warehouse_Solution sol)
    {
        for (int s = 0; s < sol.supply.Count; s++)
        {
            int total = sol.supply[s].Sum();
            if (total != sol.instance.GetRequest(s))
                return false;
        }
        return true;
    }

    private Warehouse_Solution TournamentSelection(List<Warehouse_Solution> population, int tournamentSize)
    {
        var selected = population.OrderBy(x => rnd.Next()).Take(tournamentSize).ToList();
        return selected.OrderByDescending(Fitness).First();
    }

    private Warehouse_Solution Crossover(Warehouse_Solution parent1, Warehouse_Solution parent2)
    {
        var child = parent1.Clone();
        var crossoverPoints = new HashSet<int>();

        // Select random crossover points
        int numPoints = rnd.Next(1, 4); // 1-3 crossover points
        while (crossoverPoints.Count < numPoints)
        {
            crossoverPoints.Add(rnd.Next(0, child.supply.Count));
        }

        // Perform crossover at selected points
        bool useParent1 = true;
        for (int s = 0; s < child.supply.Count; s++)
        {
            if (crossoverPoints.Contains(s))
                useParent1 = !useParent1;

            if (!useParent1)
            {
                // Remove current assignments
                for (int w = 0; w < child.supply[s].Count; w++)
                {
                    child.RemoveAssignment(s, w, child.supply[s][w]);
                }

                // Copy assignments from parent2
                for (int w = 0; w < parent2.supply[s].Count; w++)
                {
                    if (parent2.supply[s][w] > 0 && child.CanAssign(s, w, parent2.supply[s][w]))
                    {
                        child.Assign(s, w, parent2.supply[s][w]);
                    }
                }
            }
        }

        return child;
    }

    private Warehouse_Solution Mutate(Warehouse_Solution solution, double mutationRate)
    {
        if (rnd.NextDouble() < mutationRate)
        {
            // Try different mutation strategies
            int strategy = rnd.Next(3);
            switch (strategy)
            {
                case 0:
                    return solution.RedistributeGoods(rnd);
                case 1:
                    return SwapWarehouses(solution);
                case 2:
                    return ReassignStore(solution);
                default:
                    return solution;
            }
        }
        return solution;
    }

    private Warehouse_Solution SwapWarehouses(Warehouse_Solution solution)
    {
        var sol = solution.Clone();
        var store = rnd.Next(sol.supply.Count);
        var currentWarehouse = sol.FindCurrentSupplier(store);
        
        if (currentWarehouse != -1)
        {
            var alternativeWarehouses = Enumerable.Range(0, sol.instance.Warehouses)
                .Where(w => w != currentWarehouse)
                .OrderBy(w => sol.instance.GetSupplyCost(store, w))
                .ToList();

            foreach (var newWarehouse in alternativeWarehouses)
            {
                if (sol.CanAssign(store, newWarehouse, sol.instance.GetRequest(store)))
                {
                    sol.SwapSupplier(store, currentWarehouse, newWarehouse);
                    break;
                }
            }
        }
        return sol;
    }

    private Warehouse_Solution ReassignStore(Warehouse_Solution solution)
    {
        var sol = solution.Clone();
        var store = rnd.Next(sol.supply.Count);
        var demand = sol.instance.GetRequest(store);

        // Remove current assignments
        for (int w = 0; w < sol.supply[store].Count; w++)
        {
            sol.RemoveAssignment(store, w, sol.supply[store][w]);
        }

        // Try to reassign to different warehouses
        var warehouses = Enumerable.Range(0, sol.instance.Warehouses)
            .OrderBy(w => sol.instance.GetSupplyCost(store, w))
            .ToList();

        foreach (var warehouse in warehouses)
        {
            if (sol.CanAssign(store, warehouse, demand))
            {
                sol.Assign(store, warehouse, demand);
                break;
            }
        }

        return sol;
    }

    private void AssignStoresToWarehouses(Warehouse_Instance instance, Warehouse_Solution solution, List<int> selectedWarehouses, List<int> selectedStores)
    {
        foreach (var store in selectedStores)
        {
            int demand = instance.GetRequest(store);

            foreach (var warehouse in selectedWarehouses)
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