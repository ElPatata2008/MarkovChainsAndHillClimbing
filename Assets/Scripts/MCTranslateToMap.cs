using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class MCTranslateToMap : MonoBehaviour
{
    [Header("Configuration")]
    public Tilemap sampleMap;
    public Tilemap result;
    public List<TileSample> tiles;
    public Dictionary<char, TileBase> charToTile = new Dictionary<char, TileBase>();
    public Dictionary<TileBase, char> tileToChar = new Dictionary<TileBase, char>();
    [System.NonSerialized] public MarkovChains markov = new MarkovChains();

    [Header("References")]
    public SampleEditor sEditor;
    public MarkovCamera mc;
    public TMP_InputField Order;
    public TMP_InputField TargetLength;
    public Toggle Orientation;
    public Animator CamAnimator;
    public TextMeshProUGUI alertTMP;
    public GameObject Editor;
    public GameObject Preview;

    void Awake() {
        foreach (TileSample pair in tiles) {
            charToTile.Add(pair.c, pair.tile);
            tileToChar.Add(pair.tile, pair.c);
        }
    }
    void Start()
    {
        ChangeTargetLength(TargetLength.text);
        ChangeOrder(Order.text);
        ChangeOrientation(Orientation.isOn);
    }

    public bool GridToMap(List<List<char>> grid) {
        if (grid == null) return false;
        result.ClearAllTiles();
        int height = grid.Count;
        for (int y = 0; y < height; ++y) {
            for (int x = 0; x < grid[y].Count; ++x) {
                TileBase tile = charToTile[grid[y][x]];
                result.SetTile(new Vector3Int(x, height - 1 - y, 0), tile);
            }
        }
        return true;
    }
    public List<List<char>> MapToGrid(int width) {
        List<List<char>> grid = new List<List<char>>();
        for (int y = 0; y < markov.MapHeight; ++y) {
            List<char> column = new List<char>();
            for (int x = 0; x < width; ++x) {
                TileBase tile = sampleMap.GetTile(new Vector3Int(x, markov.MapHeight - 1 - y, 0));
                char key = tile == null ? '-' : tileToChar.TryGetValue(tile, out char c) ? c : '-';
                column.Add(key);
            }
            grid.Add(column);
        }
        return grid;
    }

    public int GetMapHeight() => markov.MapHeight;

    public void AddSample() {
        sampleMap.CompressBounds();
        if (sampleMap.cellBounds.size.x == 0 || sampleMap.cellBounds.size.y == 0)
        {
            StopAllCoroutines();
            StartCoroutine(AlertText("Sample is empty"));
            return;
        }
        List<List<char>> sample = MapToGrid(sEditor.sampleWidth);
        markov.samples.Add(sample);
        sampleMap.ClearAllTiles();
        StopAllCoroutines();
        StartCoroutine(AlertText("Sample Added"));
    }
    public void ClearCurrentSample()
    {
        sampleMap.CompressBounds();
        if (sampleMap.cellBounds.size.x == 0 || sampleMap.cellBounds.size.y == 0)
        {
            StopAllCoroutines();
            StartCoroutine(AlertText("Sample is empty"));
            return;
        }
        sampleMap.ClearAllTiles();
    }

    public void ClearAllSamples()
    {
        if (markov.samples.Count == 0)
        {
            StopAllCoroutines();
            StartCoroutine(AlertText("No Samples Added"));
            return;
        }
        StopAllCoroutines();
        StartCoroutine(AlertText("ALL SAMPLES CLEARED"));
        markov.samples.Clear();
    }

    public void ChangeOrientation(bool v) => markov.horizontal = v;
    public void ChangeTargetLength(string value)
    {
        int v = int.TryParse(value, out int tl) ? tl : 1;
        if (v <= 0) {
            StopAllCoroutines();
            StartCoroutine(AlertText("Target Length cannot be 0 or lower"));
        }
        int newValue = v <= 0 ? 1 : v;
        if (markov.order > newValue) {
            StopAllCoroutines();
            StartCoroutine(AlertText("Target Length cannot be lower than Order"));
            markov.order = newValue;
            Order.SetTextWithoutNotify(newValue.ToString());
        }
        TargetLength.SetTextWithoutNotify(newValue.ToString());
        markov.targetLength = newValue;
    }
    public void ChangeOrder(string value)
    {
        int v = int.TryParse(value, out int o) ? o : 1;
        if (v <= 0)
        {
            StopAllCoroutines();
            StartCoroutine(AlertText("Order cannot be 0 or lower"));
        }
        int check0 = v <= 0 ? 1 : v;
        if (check0 > markov.targetLength)
        {
            StopAllCoroutines();
            StartCoroutine(AlertText("Order cannot be higher than Target Length"));
        }
        int checktl = check0 > markov.targetLength ? markov.targetLength : check0;
        Order.SetTextWithoutNotify(checktl.ToString());
        markov.order = checktl;
    }

    public void Comence() {
        markov.Clear();
        if (markov.samples.Count == 0) {
            StopAllCoroutines();
            StartCoroutine(AlertText("No samples Added"));
            return;
        }
        for (int i = 0; i < markov.samples.Count; ++i) markov.Train(markov.samples[i]);
        bool r = GridToMap(markov.Generate());
        if (!r) {
            StopAllCoroutines();
            StartCoroutine(AlertText("Sample must be bigger than Order"));
            return;
        }
        sEditor.canEdit = false;
        mc.canPan = true;
        var limits = GetResultLimits();
        mc.UpdateLimits(limits.Item1, limits.Item2);
        Editor.SetActive(false);
        Preview.SetActive(true);
        CamAnimator.SetBool("Generated", true);
    }

    public void ReturnToEdit()
    {
        CamAnimator.SetBool("Generated", false);
        Editor.SetActive(true);
        Preview.SetActive(false);
        sEditor.canEdit = true;
        mc.canPan = false;
        Vector3 pos = mc.cam.transform.parent.transform.position;
        mc.cam.transform.parent.transform.position = new Vector3(0, pos.y, pos.z);
    }

    public (float, float) GetResultLimits()
    {
        float halfWidth = mc.cam.orthographicSize * mc.cam.aspect;
        float left = result.CellToWorld(new Vector3Int(0, 0, 0)).x;
        float right = result.CellToWorld(new Vector3Int(result.size.x, 0, 0)).x;

        float minX = left + halfWidth - halfWidth / 2;
        float maxX = right - halfWidth + halfWidth / 2;

        if (maxX < minX) minX = maxX = (left + right) / 2; 

        var limits = (minX, maxX);

        return limits;
    }

    public IEnumerator AlertText(string alert)
    {
        alertTMP.color = new Color(1f, 1f, 1f, 1f);
        alertTMP.gameObject.SetActive(true);
        alertTMP.text = alert;
        yield return new WaitForSeconds(1.5f);
        for (float i = 0f; i < 1f; i += 0.05f)
        {
            alertTMP.color = new Color(1f, 1f, 1f, 1f - i);
            yield return new WaitForSeconds(0.01f);
        }

        alertTMP.gameObject.SetActive(false);
    }
}
