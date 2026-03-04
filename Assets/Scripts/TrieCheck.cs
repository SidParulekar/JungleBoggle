using UnityEngine;

public class TrieCheck
{
    private class Node
    {
        public Node[] children = new Node[26];
        public bool isWord;
    }

    private Node _root = new Node();

    // Insert an uppercase word with chars(A-Z)
    public void Insert(string word)
    {
        Node node = _root;
        foreach (char c in word)
        {
            if (c < 'A' || c > 'Z') continue;
            int idx = c - 'A';
            if (node.children[idx] == null) node.children[idx] = new Node();
            node = node.children[idx];
        }
        node.isWord = true;
    }   

    // Check if any stored word starts with this prefix
    // If current prefix is not there for any word in the list stop exploring
    public bool HasPrefix(string prefix)
    {
        Node node = _root;
        foreach (char c in prefix)
        {
            if (c < 'A' || c > 'Z') return false;
            node = node.children[c - 'A'];
            if (node == null) return false;
        }
        return true;
    }
}
