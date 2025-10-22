using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public int money = 0;
    public int weed = 0;

    public int weedPrice = 10;
    public int weedDropCost = 50;

    public delegate void OnStatsChanged();
    public event OnStatsChanged onStatsChanged;
    public void NotifyStatsChanged()
    {
        onStatsChanged?.Invoke();
    }



    public void AddMoney(int amount)
    {
        money += amount;
        onStatsChanged?.Invoke();
    }

    public void AddWeed(int amount)
    {
        weed += amount;
        onStatsChanged?.Invoke();
    }

    public bool SellWeed()
    {
        if (weed > 0)
        {
            weed--;
            AddMoney(weedPrice);
            return true;
        }
        return false;
    }

    public bool CanBuyWeedDrop()
    {
        return money >= weedDropCost;
    }

    public void SpendForWeedDrop()
    {
        money -= weedDropCost;
        onStatsChanged?.Invoke();
    }

    public void ResetStats()
    {
        money = 0;
        weed = 0;
        onStatsChanged?.Invoke();
    }
}
