using System;
using System.Collections.Generic;
using System.Linq;

public class Warehouse_Solution
{
    public Warehouse_Instance instance;
    private double supplyCost = 0;
    private int openingCost = 0;
    public List<List<int>> supply;
    private List<int> assignedGoods;
    private List<int> load;
    private List<List<int>> incompatibilities;
    private List<HashSet<int>> suppliedStores;
    private List<List<int>> sortedWarehousesByCost;
    private List<HashSet<int>> suppliedWarehouses;
    private List<int> nonEmptyIndices = new List<int>();
    private Dictionary<int, double> storeCostCache = new Dictionary<int, double>();
    private bool isCacheValid = false;

    public Warehouse_Solution(Warehouse_Instance instance)
    {
        this.instance = instance;
        Initialize();
    }

    private void Initialize()
    {
        supply = new List<List<int>>();
        assignedGoods = new List<int>();
        load = new List<int>();
        incompatibilities = new List<List<int>>();
        suppliedStores = new List<HashSet<int>>();
        sortedWarehousesByCost = new List<List<int>>();
        suppliedWarehouses = new List<HashSet<int>>();

        for (int s = 0; s < instance.Stores; s++)
        {
            supply.Add(new List<int>(new int[instance.Warehouses]));
            assignedGoods.Add(0);

            var warehouseCosts = Enumerable.Range(0, instance.Warehouses)
                .Select(w => new { Warehouse = w, Cost = instance.GetSupplyCost(s, w) })
                .OrderBy(x => x.Cost)
                .Select(x => x.Warehouse)
                .ToList();

            sortedWarehousesByCost.Add(warehouseCosts);
            suppliedWarehouses.Add(new HashSet<int>());
        }

        for (int w = 0; w < instance.Warehouses; w++)
        {
            load.Add(0);
            incompatibilities.Add(new List<int>(new int[instance.Stores]));
            suppliedStores.Add(new HashSet<int>());
        }
    }

    public double TotalCost => this.supplyCost + this.openingCost;

    private void InvalidateCache()
    {
        isCacheValid = false;
        storeCostCache.Clear();
    }

    public double GetStoreCost(int store)
    {
        if (!isCacheValid || !storeCostCache.ContainsKey(store))
        {
            double cost = 0;
            for (int w = 0; w < instance.Warehouses; w++)
            {
                if (supply[store][w] > 0)
                {
                    cost += instance.GetSupplyCost(store, w) * supply[store][w];
                }
            }
            storeCostCache[store] = cost;
        }
        return storeCostCache[store];
    }

    // Constraint 1: The total quantity of goods taken from a warehouse cannot exceed its capacity.
    // Constraint 4: Two incompatible stores cannot be supplied by the same warehouse.
    public bool CanAssign(int store, int warehouse, int quantity)
    {
        if (this.load[warehouse] + quantity > instance.GetCapacity(warehouse)) // Constraint 1
            return false;

        foreach (var otherStore in this.suppliedStores[warehouse]) // Constraint 4
        {
            if (instance.AreStoresIncompatible(store, otherStore))
                return false;
        }
        return true;
    }

    // Constraint 2: The total quantity of goods brought to a store must be exactly equal to its request.
    // Constraint 3: Goods can be moved only from open warehouses.
    public void Assign(int s, int w, int q)
    {
        if (supply[s][w] == 0)
        {
            foreach (var s2 in Enumerable.Range(0, instance.Stores))
            {
                if (instance.AreStoresIncompatible(s, s2))
                {
                    incompatibilities[w][s2]++;
                }
            }
            suppliedStores[w].Add(s);
            suppliedWarehouses[s].Add(w);
        }

        supply[s][w] += q;
        assignedGoods[s] += q; // Constraint 2
        supplyCost += instance.GetSupplyCost(s, w) * q;

        if (load[w] == 0) // Constraint 3
            openingCost += instance.GetFixedCost(w);

        load[w] += q;
        InvalidateCache();
    }

    // Operator 1: Change supplier to cheaper warehouse if possible
    public void ImproveSolutionDeterministically()
    {
        for (int store = 0; store < instance.Stores; store++)
        {
            int currentWarehouse = FindCurrentSupplier(store);
            int demand = instance.GetRequest(store);
            double currentCost = instance.GetSupplyCost(store, currentWarehouse);

            foreach (int w in sortedWarehousesByCost[store])
            {
                if (w == currentWarehouse) continue;
                double newCost = instance.GetSupplyCost(store, w);

                if (newCost < currentCost && CanAssign(store, w, demand))
                {
                    SwapSupplier(store, currentWarehouse, w);
                    break;
                }
            }
        }

        // Operator 2: Redistribute goods more efficiently
        for (int store = 0; store < instance.Stores; store++)
        {
            TryRedistributeStoreGoodsDeterministically(store);
        }
    }

    private bool TryRedistributeStoreGoodsDeterministically(int store)
    {
        var originalDistribution = new List<int>(supply[store]);
        ResetDistributionForStore(store);
        int totalGoods = instance.GetRequest(store);

        foreach (int warehouse in sortedWarehousesByCost[store])
        {
            int maxAssignable = Math.Min(totalGoods, instance.GetCapacity(warehouse) - load[warehouse]);

            if (maxAssignable > 0 && CanAssign(store, warehouse, maxAssignable))
            {
                Assign(store, warehouse, maxAssignable);
                totalGoods -= maxAssignable;

                if (totalGoods == 0)
                    break;
            }
        }

        if (totalGoods > 0)
        {
            RestoreOriginalDistribution(store, originalDistribution);
            return false;
        }

        return true;
    }

    public void ResetDistributionForStore(int store)
    {
        for (int warehouse = 0; warehouse < instance.Warehouses; warehouse++)
        {
            if (supply[store][warehouse] > 0)
            {
                supplyCost -= instance.GetSupplyCost(store, warehouse) * supply[store][warehouse];
                load[warehouse] -= supply[store][warehouse];
                if (load[warehouse] == 0)
                    openingCost -= instance.GetFixedCost(warehouse);

                supply[store][warehouse] = 0;
                suppliedWarehouses[store].Remove(warehouse);
                suppliedStores[warehouse].Remove(store);
            }
        }
    }

    public void RestoreOriginalDistribution(int store, List<int> originalDistribution)
    {
        for (int warehouse = 0; warehouse < instance.Warehouses; warehouse++)
        {
            int quantityRestored = originalDistribution[warehouse];
            if (quantityRestored > 0)
            {
                Assign(store, warehouse, quantityRestored);
            }
        }
    }

    public void SwapSupplier(int store, int oldWarehouse, int newWarehouse)
    {
        int quantity = supply[store][oldWarehouse];
        supplyCost -= instance.GetSupplyCost(store, oldWarehouse) * quantity;
        load[oldWarehouse] -= quantity;
        if (load[oldWarehouse] == 0)
            openingCost -= instance.GetFixedCost(oldWarehouse);

        supply[store][oldWarehouse] = 0;
        suppliedWarehouses[store].Remove(oldWarehouse);
        suppliedStores[oldWarehouse].Remove(store);

        if (quantity > 0)
        {
            Assign(store, newWarehouse, quantity);
        }
    }

    public int FindCurrentSupplier(int store)
    {
        for (int warehouse = 0; warehouse < instance.Warehouses; warehouse++)
        {
            if (supply[store][warehouse] > 0)
                return warehouse;
        }
        return -1;
    }

    public Warehouse_Solution Clone()
    {
        Warehouse_Solution cloned = new Warehouse_Solution(this.instance);

        cloned.supplyCost = this.supplyCost;
        cloned.openingCost = this.openingCost;

        cloned.supply = this.supply.Select(row => new List<int>(row)).ToList();
        cloned.assignedGoods = new List<int>(this.assignedGoods);
        cloned.load = new List<int>(this.load);
        cloned.incompatibilities = this.incompatibilities.Select(row => new List<int>(row)).ToList();
        cloned.suppliedStores = this.suppliedStores.Select(set => new HashSet<int>(set)).ToList();
        cloned.suppliedWarehouses = this.suppliedWarehouses.Select(set => new HashSet<int>(set)).ToList();
        cloned.nonEmptyIndices = new List<int>(this.nonEmptyIndices);

        cloned.sortedWarehousesByCost = this.sortedWarehousesByCost
            .Select(list => new List<int>(list)).ToList();

        return cloned;
    }
    public void RemoveAssignment(int store, int warehouse, int quantity)
    {
        if (supply[store][warehouse] > 0)
        {
            int removed = Math.Min(quantity, supply[store][warehouse]);
            supply[store][warehouse] -= removed;
            supplyCost -= instance.GetSupplyCost(store, warehouse) * removed;
            load[warehouse] -= removed;
            assignedGoods[store] -= removed;

            if (supply[store][warehouse] == 0)
            {
                suppliedWarehouses[store].Remove(warehouse);
                suppliedStores[warehouse].Remove(store);

                foreach (int otherStore in Enumerable.Range(0, instance.Stores))
                {
                    if (instance.AreStoresIncompatible(store, otherStore))
                        incompatibilities[warehouse][otherStore]--;
                }

                if (load[warehouse] == 0)
                {
                    openingCost -= instance.GetFixedCost(warehouse);
                    nonEmptyIndices.Remove(warehouse);
                }
            }
        }
    }

    public Warehouse_Solution RedistributeGoods(Random rng)
    {
        if (nonEmptyIndices.Count == 0)
            TestFunc();

        var storesToModify = new HashSet<int>(
            Enumerable.Range(0, instance.Stores)
                .OrderBy(x => rng.Next())
                .Take(Math.Max(1, instance.Stores / 4)) // Modify up to 25% of stores
        );

        while (storesToModify.Any())
        {
            int store = storesToModify.First();
            if (TryRedistributeStoreGoods(store, rng))
            {
                storesToModify.Remove(store);
            }
            else
            {
                storesToModify.Remove(store);
                var newCandidates = Enumerable.Range(0, instance.Stores)
                    .Except(storesToModify)
                    .OrderBy(x => GetStoreCost(x)) // Prioritize expensive stores
                    .ToList();
                
                if (newCandidates.Any())
                {
                    storesToModify.Add(newCandidates[rng.Next(Math.Min(3, newCandidates.Count))]);
                }
                else
                {
                    break;
                }
            }
        }

        return this;
    }
    private bool TryRedistributeStoreGoods(int store, Random rng)
    {
        var originalDistribution = new List<int>(supply[store]);
        ResetDistributionForStore(store);
        int totalGoods = instance.GetRequest(store);

        // Try to use cheaper warehouses first
        var warehousesToConsider = sortedWarehousesByCost[store]
            .OrderBy(w => rng.NextDouble() * instance.GetSupplyCost(store, w))
            .ToList();

        foreach (int warehouse in warehousesToConsider)
        {
            int capacityLeft = instance.GetCapacity(warehouse) - load[warehouse];
            if (capacityLeft <= 0 || !CanAssign(store, warehouse, 1))
                continue;

            int assignQty = Math.Min(totalGoods, capacityLeft);
            if (assignQty > 0)
            {
                Assign(store, warehouse, assignQty);
                totalGoods -= assignQty;
                if (totalGoods <= 0)
                    break;
            }
        }

        if (totalGoods > 0)
        {
            RestoreOriginalDistribution(store, originalDistribution);
            return false;
        }

        return true;
    }

    public void TestFunc()
    {
        nonEmptyIndices.Clear();
        for (int w = 0; w < suppliedStores.Count; w++)
        {
            if (suppliedStores[w].Count > 0)
            {
                nonEmptyIndices.Add(w);
            }
        }
    }

    public double SupplyCost { get { return supplyCost; } }
    public int OpeningCost { get { return openingCost; } }
}
