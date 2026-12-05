using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class HCTranslateToMap : MonoBehaviour
{
    public Camera cam;
    private Color selectedColor = Color.white;
    private Color unselectedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    public bool finishedSearch = false;
    public bool canSelect = true;
    public bool canLock = true;


    [Header("References")]
    public TMP_InputField tmpEnemyGoal;
    public TextMeshProUGUI tmpRangedRatioGoal;
    public TMP_InputField tmpWallGoal;
    public TextMeshProUGUI tmpEnemyWeight;
    public TextMeshProUGUI tmpRatioWeight;
    public TextMeshProUGUI tmpWallWeight;
    public TextMeshProUGUI tmpClusterWeight;
    public TextMeshProUGUI tmpCoverWeight;
    public TextMeshProUGUI tmpSpreadWeight;
    public TMP_InputField tmpIterations;

    public List<TextMeshPro> fitnessCandidateText;



    [Header("Configuration")]
    public Tilemap current;
    public Tilemap locks;
    public TileBase lockTile;
    public List<Tilemap> candidateMaps;
    public int selectedIndex = -1;
    public List<TileSample> tiles;
    public Dictionary<char, TileBase> charToTile = new Dictionary<char, TileBase>();
    public Dictionary<TileBase, char> tileToChar = new Dictionary<TileBase, char>();
    [System.NonSerialized] public HillClimbing hillClimbing;
    public HCSettings settings = new HCSettings();

    void Awake() {
        List<char> tileChars = new List<char>();
        foreach (TileSample pair in tiles) {
            if (pair.c != 'S' && pair.c != 'X') tileChars.Add(pair.c);
            charToTile.Add(pair.c, pair.tile);
            tileToChar.Add(pair.tile, pair.c);
        }
        hillClimbing = new HillClimbing(tileChars, settings);
    }
    void Start() => GetRandomState();

    void Update()
    {
        if (finishedSearch) return;
        if (Mouse.current == null) return;
        GetClicked(out Tilemap map, out int index, out Vector3Int cell);
        if (Mouse.current.leftButton.wasPressedThisFrame) {
            if (map == current)
            {
                var pos = (cell.x, cell.y);
                if (pos == hillClimbing.startPos || pos == hillClimbing.exitPos) return;
                if (!canLock) return;
                AltLock(pos); 
            }
            else if (map != null && index >= 0 && index < 5) {
                if (!canSelect) return;
                SelectCandidate(index);
            }
        }
    }

    public void GetRandomState() {
        hillClimbing.RandomRoom();
        DrawState(current, hillClimbing.currentState);
        ClearCandidates();
        DrawLocks();
    }
    public void GenerateCandidates() {
        hillClimbing.GenerateCandidates();
        for (int i = 0; i < 5; ++i) {
            DrawState(candidateMaps[i], hillClimbing.candidates[i]);
            fitnessCandidateText[i].text = hillClimbing.candidates[i].fitness.ToString("F2");
        }
        AltCanSelect(true);
    }
    public void SelectFinalResult() {
        if (selectedIndex != -1) ReplaceCurrent();
        finishedSearch = true;
        ClearCandidateSelection(unselectedColor);
    }

    public bool GetClicked(out Tilemap map, out int index, out Vector3Int cell) {
        Vector3 world = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue()); world.z = 0;
        foreach (Tilemap t in candidateMaps) {
            Vector3Int c = t.WorldToCell(world);
            if (0 <= c.x && c.x < 10 && 0 <= c.y && c.y < 10) {
                map = t; index = candidateMaps.IndexOf(t); cell = c;
                return true;
            }
        }
        Vector3Int c2 = current.WorldToCell(world);
        if (0 <= c2.x && c2.x < 10 && 0 <= c2.y && c2.y < 10) {
            map = current; index = -1; cell = c2;
            return true;
        }
        map = null; index = -1; cell = Vector3Int.zero;
        return false;
    }

    public void SelectCandidate(int idx) { 
        if (!(idx < hillClimbing.candidates.Count)) return;
        foreach(Tilemap candidate in candidateMaps) {
            if (candidateMaps.IndexOf(candidate) == idx) candidate.color = selectedColor;
            else candidate.color = unselectedColor;
        }
        selectedIndex = idx;
    }
    public void DeselectCandidate() {
        ClearCandidateSelection(selectedColor);
        selectedIndex = -1;
    }
    public void ClearCandidateSelection(Color color) { foreach (Tilemap candidate in candidateMaps) candidate.color = color; }
    public void ReplaceCurrent() {
        if (selectedIndex == -1) return;
        current.ClearAllTiles();
        hillClimbing.currentState = hillClimbing.candidates[selectedIndex];
        DrawState(current, hillClimbing.currentState);
        selectedIndex = -1;
        AltCanSelect(false);
        ClearCandidates();
        ClearCandidateSelection(selectedColor);
    }
    public void ClearCandidates() {
        for (int i = 0; i < 5; ++i) {
            candidateMaps[i].ClearAllTiles();
            hillClimbing.candidates.Clear();
            fitnessCandidateText[i].text = "0.00";
        }
    }

    public void DrawState(Tilemap map, HCState state) {
        map.ClearAllTiles();
        for (int x = 0; x < 10; ++x) {
            for (int y = 0; y < 10; ++y) {
                TileBase tile = charToTile[state.grid[x, y]];
                map.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }
    }
    public void RedrawAll() {
        DrawState(current, hillClimbing.currentState);
        for (int i = 0; i < 5; ++i) DrawState(candidateMaps[i], hillClimbing.candidates[i]);
        DrawLocks();
    }

    public void AltLock((int, int) pos) {
        hillClimbing.lockedCells[pos.Item1, pos.Item2] = !hillClimbing.lockedCells[pos.Item1, pos.Item2];
        DrawLocks();
    }
    public void DrawLocks() {
        locks.ClearAllTiles();
        for (int x = 0; x < 10; ++x) {
            for (int y = 0; y < 10; ++y) {
                if (hillClimbing.lockedCells[x, y]) locks.SetTile(new Vector3Int(x, y, 0), lockTile);
            }
        }
    }

    public void AltCanSelect(bool v) => canSelect = v;
    public void AltCanLock(bool v) => canLock = v;

    public void SetEnemyGoal(string v) {
        int value = int.TryParse(v, out int goal) ? goal : 1;
        int newGoal = value < 0 ? 0 : value;
        tmpEnemyGoal.text = newGoal.ToString();
        hillClimbing.settings.enemyGoal = newGoal;
    }
    public void SetRangedRatioGoal(float v) {
        tmpRangedRatioGoal.text = v.ToString("F2");
        hillClimbing.settings.rangedRatioGoal = v;
    }
    public void SetWallGoal(string v) {
        int value = int.TryParse(v, out int goal) ? goal : 1;
        int newGoal = value < 0 ? 0 : value;
        tmpWallGoal.text = newGoal.ToString();
        hillClimbing.settings.wallGoal = newGoal;
    }
    public void SetEnemyWeight(float v) {
        tmpEnemyWeight.text = v.ToString("F2");
        hillClimbing.settings.enemyWeight = v;
    }
    public void SetRatioWeight(float v) {
        tmpRatioWeight.text = v.ToString("F2");
        hillClimbing.settings.ratioWeight = v;
    }
    public void SetWallWeight(float v) {
        tmpWallWeight.text = v.ToString("F2");
        hillClimbing.settings.wallWeight = v;
    }
    public void SetClusterWeight(float v) {
        tmpClusterWeight.text = v.ToString("F2");
        hillClimbing.settings.clusterWeight = v;
    }
    public void SetCoverWeight(float v) {
        tmpCoverWeight.text = v.ToString("F2");
        hillClimbing.settings.coverWeight = v;
    }
    public void SetSpreadWeight(float v) {
        tmpSpreadWeight.text = v.ToString("F2");
        hillClimbing.settings.spreadWeight  = v;
    }
    public void SetIterations(string v) {
        int value = int.TryParse(v, out int it) ? it : 1;
        int newIts = value <= 0 ? 1 : value;
        tmpIterations.text = newIts.ToString("F2");
        hillClimbing.settings.iterations = newIts;
    }

}
