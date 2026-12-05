using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public struct HCState { public char[,] grid; public float fitness; }
[Serializable] public sealed class HCSettings
{
    // Goals
    public int enemyGoal = 6;
    public float rangedRatioGoal = 0.5f;
    public int wallGoal = 25;
    
    // Weights
    public float enemyWeight = 1f, ratioWeight = 1f, wallWeight = 1f;
    public float clusterWeight = 1f, coverWeight = 1f, spreadWeight = 1f;

    public int iterations = 200;

    public HCSettings() {}

}
public sealed class HillClimbing {
    public List<HCState> candidates = new List<HCState>();
    public List<char> tiles = new List<char>();
    public HCState currentState;
    public bool[,] lockedCells = new bool[10, 10];
    public HCSettings settings;
    private float mutationRate = 0.5f;

    private readonly (int, int)[] dir = new (int, int)[]{ (0, 1), (-1, 0), (0, -1), (1, 0) };
    const char RangedEnemy = 'R';
    const char MeleeEnemy = 'M';
    const char Wall = 'W';
    const char Start = 'S';
    public (int, int) startPos, exitPos;
    const char Exit = 'X';

    public HillClimbing(List<char> tiles, HCSettings settings) {
        this.tiles = tiles;
        this.settings = settings;
    }

    public void RandomRoom() {
        char[,] grid = new char[10, 10];
        lockedCells = new bool[10, 10];
        List<(char, double)> tileChances = new List<(char, double)>() {
            ('F', 70.0), ('W', 20.0),
            ('R',  5.0), ('M',  5.0),
        };

        for (int x = 0; x < 10; ++x) {
            for (int y = 0; y < 10; ++y) {
                grid[x, y] = RandomSelection.SelectRandom(tileChances);
            }
        }

        int startX = Random.Range(0, 10); grid[startX, 0] = Start;
        lockedCells[startX, 0] = true; startPos = (startX, 0);
        int exitX = Random.Range(0, 10); grid[exitX, 9] = Exit;
        lockedCells[exitX, 9] = true; exitPos = (exitX, 9);

        currentState.grid = (char[,])grid.Clone();
        currentState.fitness = Evaluate(currentState);
    }

    private List<(int, int)> GetUnlockedCells(bool[,] lockeds) {
        var freeCells = new List<(int, int)>();
        for (int x = 0; x < lockeds.GetLength(0); x++) {
            for (int y = 0; y < lockeds.GetLength(1); y++) {
                if (!lockeds[x, y]) {
                    freeCells.Add((x, y));
                }
            }
        }
        return freeCells;
    }

    private HCState CloneState(HCState state) => new HCState {
        grid = (char[,])state.grid.Clone(),
        fitness = state.fitness
    };
    public HCState Neighbor(HCState state) {
        HCState n = CloneState(state);
        List<(int, int)> unlockedCells = GetUnlockedCells(lockedCells);
        if (unlockedCells.Count == 0) return n;
        if (Random.Range(0.0f, 1.0f) < mutationRate) {
            (int, int) cell = unlockedCells[Random.Range(0, unlockedCells.Count)];
            char newTile = tiles[Random.Range(0, tiles.Count)];
            n.grid[cell.Item1, cell.Item2] = newTile;
        } else {
            (int, int) cell1 = unlockedCells[Random.Range(0, unlockedCells.Count)];
            unlockedCells.Remove(cell1);
            (int, int) cell2 = unlockedCells[Random.Range(0, unlockedCells.Count)];
            char temp = n.grid[cell1.Item1, cell1.Item2];
            n.grid[cell1.Item1, cell1.Item2] = n.grid[cell2.Item1, cell2.Item2];
            n.grid[cell2.Item1, cell2.Item2] = temp;
        }
        return n;
    }

    private float Goal(float v, float goal, int max) => Mathf.Clamp01(1.0f - Mathf.Abs(v - goal) / max);
    private int[,] BFSDistance(char[,] grid, (int, int) start)
    {
        int[,] dist = new int[10, 10];
        for (int x = 0; x < 10; ++x) { for (int y = 0; y < 10; ++y) { dist[x, y] = -1; }}
        Queue<(int, int)> queue = new Queue<(int, int)>();
        queue.Enqueue(start);
        dist[start.Item1, start.Item2] = 0;
        while (queue.Count != 0) {
            var n = queue.Dequeue();
            for (int d = 0; d < 4; ++d) {
                int dx = n.Item1 + dir[d].Item1;
                int dy = n.Item2 + dir[d].Item2;
                if (dx < 0 || dx > 9 || dy < 0 || dy > 9) continue;
                if (grid[dx, dy] == Wall) continue;
                if (dist[dx, dy] != -1) continue;
                dist[dx, dy] = dist[n.Item1, n.Item2] + 1;
                queue.Enqueue((dx, dy));
            }
        }
        return dist;
    }
    private float WeightedAverage(float n) {
        float totalWeight = settings.clusterWeight +
                            settings.coverWeight +
                            settings.enemyWeight +
                            settings.ratioWeight + 
                            settings.spreadWeight + 
                            settings.wallWeight;
        return totalWeight != 0 ? n / totalWeight : 0;
    }
    private void CalculateQuality(HCState state,
        int wallCount, int rangedEnemyCount, int enemyCount,
        out float fGrouped, out float fCover, out float fSpread)
    {
        int groupedWalls = 0;
        int coveredRanged = 0;
        int unclutteredEnemies = 0;
        for (int x = 0; x < 10; ++x) {
            for (int y = 0; y < 10; ++y) {
                bool wallAdjacent = false;
                bool rangedNextToWall = false;
                bool enemyCompany = false;
                bool tileIsEnemy = false;
                char tile = state.grid[x, y];
                for (int d = 0; d < 4; ++d) {
                    int dx = x + dir[d].Item1;
                    int dy = y + dir[d].Item2;
                    if (dx < 0 || dx > 9 || dy < 0 || dy > 9) continue;
                    char dTile = state.grid[dx, dy];
                    switch(tile) {
                        case Wall: { if (dTile == Wall) wallAdjacent = true; } break;
                        case RangedEnemy: {
                                if (dTile == Wall) rangedNextToWall = true;
                                if (dTile == RangedEnemy || dTile == MeleeEnemy) enemyCompany = true;
                                tileIsEnemy = true;
                            } break;
                        case MeleeEnemy: { 
                                if (dTile == RangedEnemy || dTile == MeleeEnemy) enemyCompany = true; 
                                tileIsEnemy = true;
                            } break;
                    }
                }
                if (wallAdjacent) groupedWalls++;
                if (rangedNextToWall) coveredRanged++;
                if (!enemyCompany && tileIsEnemy) unclutteredEnemies++;
            }
        }
        fGrouped  = (float)wallCount > 0 ?        (float)groupedWalls / wallCount : 1f;
        fCover    = (float)rangedEnemyCount > 0 ? (float)coveredRanged / rangedEnemyCount : 1f;
        fSpread   = (float)enemyCount > 0 ?       (float)unclutteredEnemies / enemyCount : 1f;
    }
    public float Evaluate(HCState state)
    {
        int[,] dists = BFSDistance(state.grid, startPos);
        int reachableTiles = 0;
        for (int x = 0; x < 10; ++x) { for (int y = 0; y < 10; ++y) { if (dists[x, y] >= 0) reachableTiles++; } }
        int walkableTiles = state.grid.Cast<char>().Count(c => c != Wall);
        float connectivity = walkableTiles > 0 ? (float)reachableTiles / walkableTiles : 0;
        bool reachableExit = dists[exitPos.Item1, exitPos.Item2] >= 0;
        float restrictions = connectivity * (reachableExit ? 1f : 0.25f);

        int wallCount = state.grid.Cast<char>().Count(c => c == Wall);
        int rangedEnemyCount = state.grid.Cast<char>().Count(c => c == RangedEnemy);
        int meleeEnemyCount = state.grid.Cast<char>().Count(c => c == MeleeEnemy);
        int enemyCount = rangedEnemyCount + meleeEnemyCount;
        float enemyGoal = Goal(enemyCount, settings.enemyGoal, 20) * settings.enemyWeight;
        float rmProportion = Goal((float)rangedEnemyCount / (enemyCount == 0 ? 1 : enemyCount), settings.rangedRatioGoal, 1) * settings.ratioWeight;
        float wallDensity = Goal(wallCount, settings.wallGoal, 25) * settings.wallWeight;
        float preferences = enemyGoal + rmProportion + wallDensity; 

        CalculateQuality(state, wallCount, rangedEnemyCount, enemyCount, out float fGrouped, out float fCover, out float fSpread);
        float quality   = fGrouped * settings.clusterWeight + fCover * settings.coverWeight + fSpread * settings.spreadWeight;

        float fitness = restrictions * WeightedAverage(preferences + quality);
        return fitness;
    }

    public HCState Climb(HCState state) {
        HCState current = CloneState(state);
        current.fitness = Evaluate(current);
        for (int i = 0; i < settings.iterations; i++) {
            HCState neighbor = Neighbor(current);
            neighbor.fitness = Evaluate(neighbor);
            if (neighbor.fitness >= current.fitness) {
                current = neighbor;
            }
        }

        return current;
    }

    public void GenerateCandidates() {
        List<HCState> newCandidates = new List<HCState>();
        for (int i = 0; i < 5; ++i) {
            HCState newCandidate = Climb(currentState);
            newCandidates.Add(newCandidate);
        }
        candidates = newCandidates;
    }

    public void SelectCandidate(int index) => currentState = candidates[index];

}
