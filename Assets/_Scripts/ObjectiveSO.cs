using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

public abstract class ObjectiveSO : ScriptableObject
{
    [TextArea] public string title;
    public Sprite icon;
    public int targetCount = 1;              // for counter-style goals
    public bool showInHud = true;

    // Factory
    public abstract ObjectiveRuntime CreateRuntime();
}

// Kill zombies
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "KillZombiesObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Kill Zombies")]
public class KillZombiesObjectiveSO : ObjectiveSO
{
    public int zombieTypeFilter = -1;        // -1 any type
    public override ObjectiveRuntime CreateRuntime() => new KillZombiesObjective(this);
}

// Jump over cars
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "JumpOverCarsObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Jump Over Cars")]
public class JumpOverCarsObjectiveSO : ObjectiveSO
{
    public override ObjectiveRuntime CreateRuntime() => new JumpOverCarsObjective(this);
}

// Slide under obstacles
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "SlideUnderObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Slide Under Obstacles")]
public class SlideUnderObjectiveSO : ObjectiveSO
{
    public override ObjectiveRuntime CreateRuntime() => new SlideUnderObjective(this);
}

// Numeric code sequence (e.g., 5-9-7-1-3)
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "CodeSequenceObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Collect Code Sequence")]
public class CodeSequenceObjectiveSO : ObjectiveSO
{
    [Header("Sequence")]
    public bool generateRandom = false;
    [Min(1)] public int randomLength = 5;      // used if generateRandom = true
    public int[] sequence;                     // used if generateRandom = false
    public bool resetOnWrongDigit = true;

    public override ObjectiveRuntime CreateRuntime() => new CodeSequenceObjective(this);
}

// Survive N seconds
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "SurviveObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Survive For Duration")]
public class SurviveObjectiveSO : ObjectiveSO
{
    public float seconds = 60f;
    public override ObjectiveRuntime CreateRuntime() => new SurviveObjective(this);
}

// Kill a specific boss
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "KillBossObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Kill Boss")]
public class KillBossObjectiveSO : ObjectiveSO
{
    public string bossId = "Boss_01";
    public override ObjectiveRuntime CreateRuntime() => new KillBossObjective(this);
}
// Overcome obstacle
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "OvercomeObjectiveSO")]
[CreateAssetMenu(menuName = "Objectives/Overcome Obstacles")]
public class OvercomeObjectiveSO : ObjectiveSO
{
    public string requiredId = ""; // optional filter (e.g., "vehicle", "hurdle"), leave empty = any
    public override ObjectiveRuntime CreateRuntime() => new OvercomeObjective(this);
}
