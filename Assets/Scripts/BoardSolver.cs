using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class BoardSolver
{
    private readonly WordList _wordList;    
    
    public BoardSolver(WordList wordList)
    {
        this._wordList = wordList;        
    }

    // Find path for each word
    public Dictionary<string, List<(int r, int c)>> FindAllWordsPath(string[,] board, int minLen = 3)
    {
        Dictionary<string, List<(int, int)>> results = new Dictionary<string, List<(int, int)>>(StringComparer.OrdinalIgnoreCase);

        if (board == null || _wordList == null) return results;

        int N = board.GetLength(0);
        bool[,] visited = new bool[N, N];

        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                StringBuilder sb = new StringBuilder();
                List<(int, int)> path = new List<(int, int)>();
                DFS(board, r, c, visited, sb, path, results, minLen);
            }
        }

        return results;
    }

    /// <summary>
    /// Recursively find path for the word (positions of different tiles making up the word) and store in dictionary
    /// </summary>
    /// <param name="board"></param>
    /// <param name="r"></param>
    /// <param name="c"></param>
    /// <param name="visited"></param>
    /// <param name="sb"></param>
    /// <param name="path"></param>
    /// <param name="results"></param>
    /// <param name="minLen"></param>
    private void DFS(string[,] board, int r, int c, bool[,] visited, StringBuilder sb,
                     List<(int r, int c)> path, Dictionary<string, List<(int r, int c)>> results, int minLen)
    {
        string tile = board[r, c];
        if (string.IsNullOrEmpty(tile)) return;

        // append this tile 
        string append = tile.ToUpperInvariant();
        sb.Append(append);
        path.Add((r, c));
        visited[r, c] = true;

        string current = sb.ToString();

        // If no dictionary word starts with this prefix, stop
        if (!_wordList.trie.HasPrefix(current))
        {           
            sb.Length -= append.Length;
            path.RemoveAt(path.Count - 1);
            visited[r, c] = false;
            return;
        }

        // record word if valid and long enough (store path)
        if (current.Length >= minLen && _wordList.Contains(current))
        {
            if (!results.ContainsKey(current))
            {
                results[current] = new List<(int, int)>(path); // copy path
            }

        }

        //Loop through the tiles adjacent to current tile and call DFS recursively to find path for word
        int N = board.GetLength(0);
        for (int ar = -1; ar <= 1; ar++)
        {
            for (int ac = -1; ac <= 1; ac++)
            {
                if (ar == 0 && ac == 0) continue;

                int nr = r + ar, nc = c + ac;

                if (nr < 0 || nr >= N || nc < 0 || nc >= N) continue;

                if (visited[nr, nc]) continue; 

                DFS(board, nr, nc, visited, sb, path, results, minLen);
            }
        }
        
        //Reset the string builder, path and visited check for the next word
        sb.Length -= append.Length;
        path.RemoveAt(path.Count - 1);
        visited[r, c] = false;
    }
}