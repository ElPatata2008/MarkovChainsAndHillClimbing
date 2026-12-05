using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable] public struct TileSample { public char c; public TileBase tile; }

// Función generada para Distribución Discreta
public sealed class IntDiscreteDistribution
{
    private readonly int[] _cumulativeWeights;
    private readonly int _totalWeight;

    public IntDiscreteDistribution(List<int> weights)
    {
        if (weights.Count == 0)
            throw new ArgumentException("La lista de pesos no puede estar vacía.", nameof(weights));

        _cumulativeWeights = new int[weights.Count];
        long sum = 0;

        for (int i = 0; i < weights.Count; i++)
        {
            int w = weights[i];
            if (w < 0)
                throw new ArgumentOutOfRangeException(nameof(weights), "Los pesos no pueden ser negativos.");

            sum += w;
            if (sum > int.MaxValue)
                throw new OverflowException("La suma acumulada excede int.MaxValue.");

            _cumulativeWeights[i] = (int)sum;
        }

        _totalWeight = (int)sum;
        if (_totalWeight <= 0)
            throw new ArgumentException("La suma total de pesos debe ser mayor que 0.", nameof(weights));
    }

    public int Sample()
    {
        // En Unity, Random.Range(int minInclusive, int maxExclusive) excluye _totalWeight,
        // así que el rango válido es [0, _totalWeight - 1].
        int target = UnityEngine.Random.Range(1, _totalWeight + 1);
        int index = Array.BinarySearch(_cumulativeWeights, target);

        if (index < 0) 
            index = ~index;

        return Mathf.Clamp(index, 0, _cumulativeWeights.Length - 1);
    }
}

// Función generada para Selección aleatoria con probabilidades
public sealed class RandomSelection
{
    public static T SelectRandom<T>(IList<(T item, double chance)> items)
    {
        if (items == null || items.Count == 0) throw new ArgumentException("No elements in the list.", nameof(items));

        double totalChance = 0;
        foreach (var (_, chance) in items) {
            if (chance < 0) throw new ArgumentOutOfRangeException(nameof(items), "Chances cannot be negative.");
            totalChance += chance;
        }

        if (totalChance <= 0) throw new ArgumentException("The total chance must be positive  .", nameof(items));

        double randomValue = UnityEngine.Random.value * totalChance;
        double cumulative = 0;

        foreach (var (item, chance) in items) {
            cumulative += chance;
            if (randomValue <= cumulative) return item;
        }

        return items[^1].item;
    }
}