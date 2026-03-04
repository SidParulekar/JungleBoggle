using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "WordList", menuName = "Create/WordList")]
public class WordList : ScriptableObject
{
    // Stores the .txt file
    public TextAsset wordFile;

    // Processed data that is saved on the asset after Analyze
    public string[] words;        // the parsed words (uppercase)
    public int totalWordCount;
    public double averageWordLength;
    public int[] letterCounts = new int[26]; // counts for A..Z (index 0 = A)

    [NonSerialized] public HashSet<string> wordSet; // For storing real words and quick checking
    [NonSerialized] public TrieCheck trie;         // prefix checks for Boggle pruning

    // Process the text file by extracting all the words, converting to upper case and computing different stats
    public void ProcessWords()
    {
        if (wordFile == null)
        {
            Debug.LogWarning("WordList: No TextAsset assigned to wordFile.");
            ClearData();
            return;
        }

        // Split file into lines, trim whitespace, ignore empty lines
        var lines = wordFile.text
            .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0);

        // Get all words and convert to upper case
        words = lines.Select(s => s.ToUpperInvariant()).ToArray();
        
        totalWordCount = words.Length;

        //If text file is empty
        if (totalWordCount == 0)
        {
            ClearData();
            return;
        }

        // length stats
        averageWordLength = words.Average(w => w.Length);

        // Calculating count of each letter
        letterCounts = new int[26];
        foreach (string w in words)
        {
            foreach (char ch in w)
            {
                if (ch >= 'A' && ch <= 'Z')
                    letterCounts[ch - 'A']++;
            }
        }

        // populating the fast look up data structures with words from processed text file
        wordSet = new HashSet<string>(words);
        trie = new TrieCheck();
        foreach (string w in words) trie.Insert(w);
    }

    // Clears processed data
    public void ClearData()
    {
        words = new string[0];
        totalWordCount = 0;
        averageWordLength = 0;
        letterCounts = new int[26];
        wordSet = new HashSet<string>();
        trie = new TrieCheck();
    }

    // Quickly check if word exists
    public bool Contains(string word)
    {
        if (string.IsNullOrEmpty(word)) return false;

        if (wordSet == null && words != null)
            wordSet = new HashSet<string>(words);

        return wordSet != null && wordSet.Contains(word.ToUpperInvariant());
    }
}
