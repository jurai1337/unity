using System.Collections.Generic;
using UnityEngine;

public class ScorePopupPool : MonoBehaviour
{
    public static ScorePopupPool Instance;

    [SerializeField] private ScorePopup popupPrefab;
    [SerializeField] private int initialSize = 10;

    private Queue<ScorePopup> pool = new Queue<ScorePopup>();

    void Awake()
    {
        Instance = this;

        for (int i = 0; i < initialSize; i++)
        {
            CreateNewPopup();
        }
    }

    private ScorePopup CreateNewPopup()
    {
        var popup = Instantiate(popupPrefab, transform);
        popup.gameObject.SetActive(false);
        pool.Enqueue(popup);
        return popup;
    }

    public ScorePopup GetPopup()
    {
        if (pool.Count == 0)
        {
            CreateNewPopup();
        }

        var popup = pool.Dequeue();
        popup.gameObject.SetActive(true);
        return popup;
    }

    public void ReturnPopup(ScorePopup popup)
    {
        popup.gameObject.SetActive(false);
        pool.Enqueue(popup);
    }
}
