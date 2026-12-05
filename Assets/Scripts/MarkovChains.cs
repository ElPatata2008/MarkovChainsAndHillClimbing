using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

public class MarkovChains
{

    public Dictionary<string, Dictionary<string, int>> transitions = new Dictionary<string, Dictionary<string, int>>();
    public List<List<string>> StartContext = new List<List<string>>();
    public List<List<List<char>>> samples = new List<List<List<char>>>();
    public int order = 1;
    public int targetLength = 30;
    public bool horizontal = true;
    public readonly int MapHeight = 12;
    IntDiscreteDistribution dist;

    public MarkovChains() {}

    public void Clear() {
        transitions.Clear();
        StartContext.Clear();
    }

    public List<string> ExtractSlices(List<List<char>> sample) {
        List<string> slices = new List<string>();
        if (sample.Count == 0 || sample[0].Count == 0) return slices;

        StringBuilder newSlice = new StringBuilder();
        int width = sample[0].Count;
        int height = sample.Count;
        if (horizontal) {
            for (int x = 0; x < width; ++x) {
                for (int y = 0; y < height; ++y) newSlice.Append(sample[y][x]);
                slices.Add(newSlice.ToString());
                newSlice.Clear();
            }
        } else {
            for (int y = 0; y < height; ++y) {
                for (int x = 0; x < width; ++x) newSlice.Append(sample[y][x]);
                slices.Add(newSlice.ToString());
                newSlice.Clear();
            }
        }

        return slices;
    }

    string BuildContextKey(List<string> history) {
        StringBuilder key = new StringBuilder();
        for (int i = 0; i < history.Count; ++i) {
            if (i > 0) key.Append('|');
            key.Append(history[i]);
        }
        return key.ToString();
    }

    public void Train(List<List<char>> sample)
    {
        List<string> slices = ExtractSlices(sample);
        if (slices.Count == 0) return;
        if (slices.Count <= order) return;

        List<string> sc = new List<string>();
        for (int i = 0; i < order; ++i) sc.Add(slices[i]);
        StartContext.Add(sc);

        int size = slices.Count;
        for (int s = 0; s < size - order; ++s) {
            List<string> context = new List<string>();
            for (int c = 0; c < order; ++c) context.Add(slices[s + c]);
            string next = slices[s + order];
            string key = BuildContextKey(context);
            if (!transitions.ContainsKey(key)) transitions[key] = new Dictionary<string, int>(); 
            if (!transitions[key].ContainsKey(next)) transitions[key][next] = 0;
            transitions[key][next] += 1;
        }
    }

    public string SampleNextSlice(Dictionary<string, int> candidates) {
        List<string> options = new List<string>();
        List<int> weights = new List<int>();

        foreach (var pair in candidates) {
            options.Add(pair.Key);
            weights.Add(pair.Value);
        }

        dist = new IntDiscreteDistribution(weights);
        int rnd = dist.Sample();
        return options[rnd];
    }

    public List<List<char>> Generate() {
        List<string> generated = new List<string>();
        if (transitions.Count == 0 || StartContext.Count == 0) return null;

        int rnd = Random.Range(0, StartContext.Count);
        var slices = new List<string>(StartContext[rnd]);

        foreach (var s in slices) generated.Add(s);

        while (generated.Count < targetLength) {
            var sample = BuildContextKey(slices);
            string choseSlice;

            if (transitions.TryGetValue(sample, out Dictionary<string, int> s)) {
                choseSlice = SampleNextSlice(s);
            } else {
                slices = new List<string>(StartContext[Random.Range(0, StartContext.Count)]);
                continue;
            }
            generated.Add(choseSlice);
            slices.RemoveAt(0);
            slices.Add(choseSlice);
        }

        return SliceToGrid(generated);
    }

    public List<List<char>> SliceToGrid(List<string> slices) {
        
        int numSlices = slices.Count;
        int dimSize = slices[0].Count();

        if (horizontal)
        {
            List<List<char>> grid = Enumerable.Range(0, dimSize).Select(_ => Enumerable.Repeat('-', numSlices).ToList()).ToList();
            for (int c = 0; c < numSlices; ++c) {
                for (int r = 0; r < dimSize; ++r) {
                    grid[r][c] = (r < slices[c].Count()) ? slices[c][r] : '-';
                }
            }
            return grid;
        } else {
            List<List<char>> grid = Enumerable.Range(0, numSlices).Select(_ => Enumerable.Repeat('-', dimSize).ToList()).ToList();
            for (int r = 0; r < numSlices; ++r) {
                for (int c = 0; c < dimSize; ++c) {
                    grid[r][c] = (c < slices[r].Count()) ? slices[r][c] : '-';
                }
            }
            return grid;
        }
    }
}