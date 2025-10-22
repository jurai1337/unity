using UnityEngine;

[CreateAssetMenu(menuName = "Levels/Level")]
public class LevelSO : ScriptableObject
{
    public string levelId = "Downtown_01";
    public string displayName = "Downtown — 1";
    public string environmentKey = "Downtown";      // you can route this to your theme/tiles later
    public ObjectiveSO[] objectives;

    [Tooltip("Complete at least this many objectives to pass. If 0 or >= objectives.Length, require all.")]
    public int requiredObjectives = 0;
}

// (optional) group levels into a campaign
[CreateAssetMenu(menuName = "Levels/Campaign")]
public class CampaignSO : ScriptableObject
{
    public string campaignId = "Main";
    public LevelSO[] levels;
}
