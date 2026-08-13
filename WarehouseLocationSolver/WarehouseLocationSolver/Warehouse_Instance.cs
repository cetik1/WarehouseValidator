using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class Warehouse_Instance
{
    char[] invalidChar = new char[] { 'S', 'u', 'p', 'p', 'l', 'y', 'C', 'o', 's', 't', ' ', '=', ' ', 'I', 'n', 'c', 'm', 'p', 'a', 't', 'i', 'b', 'e', 'P', 'a', 'i', 'r', 's', '[', '|' };
    public int Stores { get; private set; }
    public int Warehouses { get; private set; }

    List<int> capacity;
    List<int> fixedCost;
    List<int> amountOfGoods;
    List<List<double>> supplyCost;
    List<(int, int)> storeIncompatibilities = new List<(int, int)>();
    List<List<bool>> incompatible;


    public Warehouse_Instance(string fileName)
    {
            ReadInstanceFromFile(fileName);
    }

private void ReadInstanceFromFile(string fileName)
{
    string[] lines = File.ReadAllLines(fileName);

    Warehouses = int.Parse(lines[0].Split('=')[1].Trim(';'));
    Stores = int.Parse(lines[1].Split('=')[1].Trim(';'));


    capacity = lines[3].Split('=')[1].Trim(new char[] { '[', ']', ' ', ';' }).Split(',').Select(int.Parse).ToList();
    fixedCost = lines[4].Split('=')[1].Trim(new char[] { '[', ']', ' ', ';' }).Split(',').Select(int.Parse).ToList();
    amountOfGoods = lines[5].Split('=')[1].Trim(new char[] { '[', ']', ' ', ';' }).Split(',').Select(int.Parse).ToList();

    supplyCost = new List<List<double>>();
        var supplyCostLines = string.Join(" ", lines.Skip(6).Take(Stores))
                                        .Split(new char[] { '\n', '|'}, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in supplyCostLines)
        {
            var test = line.TrimStart(invalidChar).Trim(new char[] { '[', '|', ']', ' ', ';', '|' }).Split(new char[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries).Select(double.Parse).ToList();
            if (test.Count() == 0)
                continue;
            supplyCost.Add(test);

        }

        int incompatibilityCount = int.Parse(lines[5 + Stores + 2].Split('=')[1].Trim(';'));


        var incompatibleLines = lines.Skip(5 + Stores + 3).Take(incompatibilityCount);

       
        incompatible = new List<List<bool>>(Stores);

        for (int i = 0; i < Stores; i++)
        {
            var innerList = new List<bool>(Stores);

            for (int j = 0; j < Stores; j++)
            {
                innerList.Add(false);
            }
            incompatible.Add(innerList);
        }

        foreach (var line in incompatibleLines)
        {
            var cleanedLine = line.TrimStart(invalidChar).Trim('[', '|', ']', ' ', ';', '|', '"');

            var pairs = cleanedLine.Split('|', StringSplitOptions.RemoveEmptyEntries);

            foreach (var pair in pairs)
            {
                var numbers = pair.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                  .Select(n => int.Parse(n.Trim()) - 1) 
                                  .ToArray();

                if (numbers.Length == 2)
                {
                    storeIncompatibilities.Add((numbers[0], numbers[1]));
                    incompatible[numbers[0]][numbers[1]] = true;
                    incompatible[numbers[1]][numbers[0]] = true;
                }
            }
        }
    }

    public int GetCapacity(int warehouseIndex)
    {
        return this.capacity[warehouseIndex];
    }

    // qekjo metod e merr sa ka nevoje qajo store per goods
    public int GetRequest(int storeIndex)
    {
        return this.amountOfGoods[storeIndex];
    }

    public bool AreStoresIncompatible(int s1, int s2)
    {
        return incompatible[s1][s2];
    }

    public int GetFixedCost(int w) => fixedCost[w];

    public double GetSupplyCost(int s, int w) => supplyCost[s][w];

}
