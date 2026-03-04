using UnityEngine;

public class WordCheckerTest : MonoBehaviour
{
    [SerializeField] public WordList wordList;

    void Start()
    {
        wordList.ProcessWords();
        Debug.Log("Contains HELLO? " + wordList.Contains("hello"));
        Debug.Log("HasPrefix TH? " + wordList.trie.HasPrefix("TH"));
    }
}
