using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class BoardGenerator : MonoBehaviour
{
    public enum SizePreset 
    { 
        Classic4 = 4, 
        Large5 = 5, 
        Custom = 0 
    }

    [Header("Size")]
    public SizePreset preset = SizePreset.Classic4;
    [Range(3, 6)] public int customSize = 4;

    [Header("Word data")]
    public WordList wordList;

    [Header("Vowels")]
    [Range(0f, 0.5f)]
    public float minVowelFraction = 0.25f; // fraction of tiles that should be vowels at minimum

    [Header("List settings")]
    [Tooltip("Rough scale for how many repeats the most frequent letter gets in the list")]
    public int listScaleForMostFrequent = 6;

    // Last generated board 
    [NonSerialized] public string[,] lastBoard;

    /// <summary>
    /// Generates board based on specified size with min number of vowels at random positions and populates rest with letters repeating based on their respctive amounts in the text file/Word List
    /// </summary>
    /// <returns></returns>
    public string[,] GenerateBoard()
    {
        int N = GetBoardSize();

        //Ensure WordList is present
        Debug.Assert(wordList != null, "BoardGenerator: Please assign a WordList asset.");

        int[] counts = wordList.letterCounts;
        //Ensure letter counts
        Debug.Assert(counts != null || counts.Length == 26, "BoardGenerator: WordList has no letterCounts. Run Analyze on the WordList first.");
        
        List<char> fullList = BuildLetterList(counts, listScaleForMostFrequent);
        List<char> vowelList = BuildVowelList(counts, listScaleForMostFrequent);
        
        if (fullList.Count == 0) fullList = DefaultFullList();
        if (vowelList.Count == 0) vowelList = DefaultVowelList();
        
        string[,] board = new string[N, N];

        // Minimum number of vowels that must appear
        int totalTiles = N * N;
        int minVowels = Mathf.Max(1, Mathf.CeilToInt(totalTiles * minVowelFraction));

        // 1) Pick distinct random positions for vowels and place them
        List<(int r, int c)> allPositions = new List<(int r, int c)>();

        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                allPositions.Add((r, c));
            }
        }
        Shuffle(allPositions);

        for (int i = 0; i < minVowels && i < allPositions.Count; i++)
        {
            (int r, int c) pos = allPositions[i];
            char chosen = SampleFromList(vowelList);
            board[pos.r, pos.c] = chosen.ToString();
        }

        // 2) Fill remaining cells from the full list
        int put = 0;
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                if (string.IsNullOrEmpty(board[r, c]))
                {
                    char chosen = SampleFromList(fullList);
                    board[r, c] = chosen.ToString();
                    put++;
                }
            }
        }

        lastBoard = board;
        return board;
    }
   

    private int GetBoardSize()
    {
        return preset == SizePreset.Custom ? Mathf.Clamp(customSize, 3, 6) : (int)preset;
    }

    public void SetBoardSize(SizePreset setSize)
    {
        preset = setSize;
    }

    /// <summary>
    /// Builds a list of letters where each letter repeats relative to its count 
    /// </summary>
    /// <param name="counts"></param>
    /// <param name="scaleMostFrequent"></param>
    /// <returns></returns>
    private List<char> BuildLetterList(int[] counts, int scaleMostFrequent)
    {
        List<char> list = new List<char>();

        int maxCount = counts.Max();
        if (maxCount <= 0)
        {
            return DefaultFullList();
        }

        //controls how many repeats each letter will have
        float multiplier = (float)scaleMostFrequent / maxCount; 
        for (int i = 0; i < 26; i++)
        {
            int repeats = Mathf.Max(1, Mathf.RoundToInt(counts[i] * multiplier));
            char ch = (char)('A' + i);
            for (int r = 0; r < repeats; r++)
            {
                list.Add(ch);
            }
        }

        return list;
    }

    private List<char> BuildVowelList(int[] counts, int scaleMostFrequent)
    {
        List<char> full = BuildLetterList(counts, scaleMostFrequent);
        return full.Where(IsVowel).ToList();
    }

    //Get letters at random from list of letters
    private char SampleFromList(List<char> list)
    {
        int idx = UnityEngine.Random.Range(0, list.Count);
        return list[idx];
    }

    private static bool IsVowel(char ch)
    {
        ch = char.ToUpperInvariant(ch);
        return ch == 'A' || ch == 'E' || ch == 'I' || ch == 'O' || ch == 'U';
    }

    //Shuffles order of board positions stored in the list
    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
    
    private List<char> DefaultFullList()
    {
        List<char> list = new List<char>();

        for (char c = 'A'; c <= 'Z'; c++)
        {
            list.Add(c);
        }

        return list;
    }

    private List<char> DefaultVowelList()
    {
        return new List<char> { 'A', 'E', 'I', 'O', 'U' };
    }

    // Test to see if board generates
    [ContextMenu("Generate & Print")]
    public void EditorGenerateAndPrint()
    {
        string[,] b = GenerateBoard();
        int N = b.GetLength(0);
        Debug.Log($"Generated {N}x{N} board:");
        for (int r = 0; r < N; r++)
        {
            string row = "";
            for (int c = 0; c < N; c++)
            {
                row += b[r, c] + " ";
            }
            Debug.Log(row);
        }
    }
}