using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUIController : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private BoardGenerator boardGenerator;   
    private WordList wordList;             // processed WordList asset 

    [Header("UI Prefabs & Containers")]
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private RectTransform boardGrid;
    [SerializeField] private TextMeshProUGUI scoreText;

    [SerializeField] private TextMeshProUGUI currentWordText;

    [SerializeField] private TextMeshProUGUI foundWordText;

    [SerializeField] private GameObject invalidMessage;

    [SerializeField] private GameObject hint;
    [SerializeField] private GameObject gameWinScreen;
    
    [Header("Timer")]
    [SerializeField] private float gameDurationSeconds = 180f; // 3 minutes
    [SerializeField] private TextMeshProUGUI timerText;        
    private float timeRemaining;
    private bool timerRunning = false;
    [SerializeField] private GameObject gameOverScreen;

    [System.NonSerialized] public bool IsPointerDown = false;

    [Header("Buttons")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button submitButton;
    [SerializeField] private Button clearButton;
    [SerializeField] private Button prefixHintButton;
    [SerializeField] private Button pathHintButton;
    [SerializeField] private Button fourSizeBoard;
    [SerializeField] private Button fiveSizeBoard;

    private string[,] board;               
    private int N;
    private TileUI[,] tileUIs;
    private List<TileUI> selectedTiles = new List<TileUI>();
    private HashSet<string> foundWords = new HashSet<string>();
    private int score = 0;

    private bool inputEnabled = true;

    [Header("Hint System")]
    private BoardSolver boardSolver;
    private Dictionary<string, List<(int r, int c)>> solverResults;
    private List<string> unfoundWordsCache = new List<string>();

    [Header("Sounds")]
    public AudioClip foundWordSound;
    public AudioClip invalidSound;
    public AudioClip selectionSound;

    public int minWordLength = 3;

    private void Start()
    {
        // Hook up buttons
        newGameButton.onClick.AddListener(NewGame);
        submitButton.onClick.AddListener(OnSubmit);
        clearButton.onClick.AddListener(ClearSelection);
        prefixHintButton.onClick.AddListener(GetPrefixHint);
        pathHintButton.onClick.AddListener(ShowRandomPathHint);
        fourSizeBoard.onClick.AddListener(() => SetBoardSize(BoardGenerator.SizePreset.Classic4));
        fiveSizeBoard.onClick.AddListener(() => SetBoardSize(BoardGenerator.SizePreset.Large5));

        if (boardGenerator != null && wordList == null) wordList = boardGenerator.wordList;

        NewGame();        
    }

    /// <summary>
    /// Generates board and builds UI tile grid
    /// </summary>
    public void NewGame()
    {
        inputEnabled = true;
        gameWinScreen.SetActive(false);
        gameOverScreen.SetActive(false);
        ClearFoundWordsUI();
        foundWords.Clear();
        score = 0;
        UpdateScoreUI();

        board = boardGenerator.GenerateBoard();
        N = board.GetLength(0);

        // Clear old tiles
        foreach (Transform t in boardGrid)
        {
            Destroy(t.gameObject);
        }
        
        GridLayoutGroup grid = boardGrid.GetComponent<GridLayoutGroup>();
        RectTransform rt = boardGrid.GetComponent<RectTransform>();

        float padding = grid.padding.left + grid.padding.right;
        float available = Mathf.Min(rt.rect.width, rt.rect.height) - padding;

        // leaves small spacing for margins and spacing
        float cellSize = Mathf.Floor((available - grid.spacing.x * (N - 1)) / N);
        grid.cellSize = new Vector2(cellSize, cellSize);

        tileUIs = new TileUI[N, N];

        // Instantiates tiles row-major
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                GameObject tile = Instantiate(tilePrefab, boardGrid);
                TileUI t = tile.GetComponent<TileUI>();
                char ch = board[r, c][0];
                t.Initialize(this, ch, r, c);
                tileUIs[r, c] = t;
            }
        }

        ClearSelection();
        StartTimer();

        BuildSolver();
    }

    public void SetBoardSize(BoardGenerator.SizePreset size)
    {
       
        boardGenerator.SetBoardSize(size);            
      
        NewGame();
    }

    private void StartTimer()
    {
        timeRemaining = gameDurationSeconds;
        timerRunning = true;
        UpdateTimerUI();
    }

    private void StopTimer()
    {
        timerRunning = false;        
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);

        timerText.text = $"{minutes:00}:{seconds:00}";
    }
    private void Update()
    {
        if (timerRunning)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                StopTimer();
                OnTimeExpired();
            }
            UpdateTimerUI();
        }
    }

    // Called when timer ends
    private void OnTimeExpired()
    {
        // disable input
        inputEnabled = false;
        gameOverScreen.SetActive(true);       
    }

    // Called by TileUI.OnPointerDown
    public void OnPointerDown(TileUI tile, PointerEventData eventData)
    {
        if (!inputEnabled) return;

        IsPointerDown = true;
        
        
    }

    // Called by TileUI.OnPointerUp
    public void OnPointerUp(TileUI tile, PointerEventData eventData)
    {
        if (!inputEnabled) return;

        IsPointerDown = false;
    }

    // Called by TileUI.OnPointerEnter while dragging
    public void OnTileHover(TileUI tile)
    {
        if (!inputEnabled || !IsPointerDown) return;
        
        TrySelectTile(tile);
        
    }
    
    public void OnTileClicked(TileUI tile)
    {
        if (!inputEnabled) return;       

        // otherwise attempt select
        TrySelectTile(tile);
    }

    /// <summary>
    /// To make sure while dragging the first cell from which dragging starts gets selected
    /// </summary>
    /// <param name="tile"></param>
    public void SelectFirstCellWhileDrag(TileUI tile)
    {
        if (selectedTiles.Count == 0)
        {
            TrySelectTile(tile);
        }
    }

    /// <summary>
    /// Select tile only if the tile is not already selected and it is a valid selection i.e. first tile selected or tile adjacent to last selected tile
    /// </summary>
    /// <param name="tile"></param>
    private void TrySelectTile(TileUI tile)
    {
        // If already selected and if it's last, deselect, else invalid
        if (selectedTiles.Contains(tile))
        {
            if (selectedTiles.Count > 0 && selectedTiles[selectedTiles.Count - 1] == tile)
            {
                DeselectLastTile();
            }
            else
            {
                tile.FlashInvalid();
            }
            return;
        }

        // If there's a last selected tile, check adjacency
        if (selectedTiles.Count > 0)
        {
            TileUI last = selectedTiles[selectedTiles.Count - 1];
            if (!IsAdjacent(last, tile))
            {
                tile.FlashInvalid();
                return;
            }
        }

        // Accept selection
        SelectTile(tile);
    }

    private bool IsAdjacent(TileUI a, TileUI b)
    {
        int rowDiff = Mathf.Abs(a.row - b.row);
        int colDiff = Mathf.Abs(a.col - b.col);
        return rowDiff <= 1 && colDiff <= 1 && !(rowDiff == 0 && colDiff == 0);
    }

    private void SelectTile(TileUI tile)
    {
        SoundManager.Instance.PlaySound(selectionSound);
        selectedTiles.Add(tile);        
        tile.SetSelected(true);
        tile.SetOrder(selectedTiles.Count);
        RefreshCurrentWord();
        HighlightValidNextMoves(); 
    }

    private void DeselectLastTile()
    {
        if (selectedTiles.Count == 0) return;

        TileUI last = selectedTiles[selectedTiles.Count - 1];
        selectedTiles.RemoveAt(selectedTiles.Count - 1);

        last.SetSelected(false);
        last.SetOrder(0);

        RefreshCurrentWord();

        // Update order numbers on remaining tiles
        for (int i = 0; i < selectedTiles.Count; i++)
        {
            selectedTiles[i].SetOrder(i + 1);
        }

        HighlightValidNextMoves();
    }

    /// <summary>
    /// Shows current word with characters of selected tiles
    /// </summary>
    private void RefreshCurrentWord()
    {
        string w = "";
        foreach (TileUI t in selectedTiles)
        {
            w += t.letterText.text;
        }

        currentWordText.text = w;

    }

    /// <summary>
    /// Highlights all possible tiles that can be selected next i.e the unselected tiles adjacent to last selected tile
    /// </summary>
    private void HighlightValidNextMoves()
    {
        // Reset all hover/normal states for non-selected tiles
        ResetTilesColor();

        if (selectedTiles.Count == 0) return;

        TileUI last = selectedTiles[selectedTiles.Count - 1];

        for (int r = Mathf.Max(0, last.row - 1); r <= Mathf.Min(N - 1, last.row + 1); r++)
        {
            for (int c = Mathf.Max(0, last.col - 1); c <= Mathf.Min(N - 1, last.col + 1); c++)
            {
                TileUI t = tileUIs[r, c];
                if (!selectedTiles.Contains(t))
                {
                    t.ValidMovesHighLight();    
                }
            }
        }
    }

    /// <summary>
    /// Unselects all tiles
    /// </summary>
    public void ClearSelection()
    {
        foreach (TileUI t in selectedTiles)
        {
            t.SetSelected(false);
            t.SetOrder(0);
        }

        ResetTilesColor();
        selectedTiles.Clear();
        RefreshCurrentWord();
    }

    private void ResetTilesColor()
    {
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                TileUI t = tileUIs[r, c];
                if (!selectedTiles.Contains(t))
                {
                    t.ResetVisual();
                }

            }
        }
    }

    public void OnSubmit()
    {
        //If selected word/tiles less than min length which is 3
        if (selectedTiles.Count < minWordLength)
        {
            foreach (TileUI t in selectedTiles)
            {
                t.FlashInvalid(0.15f);
            }
            SoundManager.Instance.PlaySound(invalidSound);            
            invalidMessage.GetComponent<TextMeshProUGUI>().text = "Selection too short. Length of word should be atleast 3 letters.";
            StartCoroutine(ShowMessageTemp(invalidMessage, 2f));
            Debug.Log("Selection too short. Length of word should be atleast 3 letters.");
            return;
        }

        string word = currentWordText.text;
        if (string.IsNullOrEmpty(word)) return;
       
        string up = word.ToUpperInvariant();

        if (!unfoundWordsCache.Any())
        {
            GameWin();
        }

        //If word already found
        if (foundWords.Contains(up))
        {            
            return;
        }

        //If word not already found then add to found words, increase score, clear selection, remove word from unfound words
        if (wordList.Contains(up))
        {
            SoundManager.Instance.PlaySound(foundWordSound);
            foundWords.Add(up);
            AddFoundWordUI(up);
            score += Mathf.Max(1, up.Length - 2); // scoring proportional to length of word
            UpdateScoreUI();

            if (unfoundWordsCache != null)
            {
                unfoundWordsCache.Remove(up);
            }

            ClearSelection();
        }
        else
        {
            foreach (TileUI t in selectedTiles)
            {
                t.FlashInvalid(0.15f);
            }
            SoundManager.Instance.PlaySound(invalidSound);
            invalidMessage.GetComponent<TextMeshProUGUI>().text = "Word Not Found";
            StartCoroutine(ShowMessageTemp(invalidMessage, 2f));
            Debug.Log("Word Not Found");
        }
    }

    private System.Collections.IEnumerator ShowMessageTemp(GameObject textObject, float duration)
    {
        textObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        textObject.SetActive(false);
    }



    private void AddFoundWordUI(string w)
    {
        ClearFoundWordsUI();

        foreach (string word in foundWords)
        {
            foundWordText.text += word + "\n"; // add each found word on a new line
        }
    }

    private void ClearFoundWordsUI()
    {
        foundWordText.text = "";
    }

    private void UpdateScoreUI()
    {
        scoreText.text = $"Score: {score}";
    }
  
    /// <summary>
    /// Find all paths of words currently on the board using Board Solver and store list of unfound words
    /// </summary>
    private void BuildSolver()
    {
        if (wordList == null || wordList.words == null || wordList.words.Length == 0)
        {
            boardSolver = null;
            solverResults = new Dictionary<string, List<(int, int)>>();
            unfoundWordsCache = new List<string>();
            return;
        }
        
        boardSolver = new BoardSolver(wordList);
        solverResults = boardSolver.FindAllWordsPath(board, minWordLength);

        // build unfound word list excluding already found
        unfoundWordsCache = solverResults.Keys.Where(w => !foundWords.Contains(w, System.StringComparer.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>
    /// Prefix hint: returns a prefix string for a random unfound word
    /// </summary>
    public void GetPrefixHint()
    {
        int prefixLength = 2;

        if (solverResults == null || solverResults.Count == 0) return;

        List<string> candidates = solverResults.Keys.Where(w => !foundWords.Contains(w, System.StringComparer.OrdinalIgnoreCase)).ToList();

        if (candidates.Count == 0) return;

        string chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)]; 

        int len = Mathf.Clamp(prefixLength, 1, System.Math.Max(1, chosen.Length - 1));
        string prefix = chosen.Substring(0, len);

        hint.GetComponent<TextMeshProUGUI>().text = $"Prefix hint: {prefix}";

        StartCoroutine(ShowMessageTemp(hint,2f));

        Debug.Log($"Prefix hint: {prefix}");       
    }

    /// <summary>
    /// Path hint: highlight tiles of a random unfound word temporarily
    /// </summary>
    public void ShowRandomPathHint()
    {
        float duration = 2f;
        StartCoroutine(ShowRandomPathHintCoroutine(duration));
    }
    private System.Collections.IEnumerator ShowRandomPathHintCoroutine(float duration)
    {
        if (solverResults == null || solverResults.Count == 0) yield break;
        List<string> candidates = solverResults.Keys.Where(w => !foundWords.Contains(w, StringComparer.OrdinalIgnoreCase)).ToList();

        if (candidates.Count == 0) yield break;

        string chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        List<(int r, int c)> path = solverResults[chosen];

        List<TileUI> tilesInPath = new List<TileUI>();

        foreach ((int r, int c) p in path)
        {
            if (p.r >= 0 && p.r < N && p.c >= 0 && p.c < N)
            {
                TileUI t = tileUIs[p.r, p.c];
                if (t != null)
                {
                    tilesInPath.Add(t);
                    t.HintHighlight();
                }
            }
        }

        //Debug.Log("Path hint word: " + chosen);

        yield return new WaitForSeconds(duration);

        foreach (TileUI t in tilesInPath)
        {
            t.ResetVisual();
        }
    } 
    
    private void GameWin()
    {
        gameWinScreen.SetActive(true);
    }
   
}
