using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;

public class ObjectiveHUD : MonoBehaviour
{
    public ObjectiveManager manager;
    public TMP_Text text;

    readonly HashSet<CodeSequenceObjective> _seqSubs = new();
    bool _dirty;
    bool _refreshDuringFlash;   // while true, we refresh every frame to turn red off on time

    RectTransform _rt;

    void OnEnable()
    {
        if (!manager) manager = FindFirstObjectByType<ObjectiveManager>();
        _rt = GetComponent<RectTransform>();

        if (manager != null)
        {
            manager.OnObjectiveProgress += OnAnyObjectiveProgress;
            manager.OnObjectiveCompleted += OnAnyObjectiveProgress;
            manager.OnLevelPassed += OnLevelPassed;

            // subscribe to already-active sequences
            foreach (var o in manager.Active) TrySubscribeSequence(o);
        }
        _dirty = true;
    }

    void OnDisable()
    {
        if (manager != null)
        {
            manager.OnObjectiveProgress -= OnAnyObjectiveProgress;
            manager.OnObjectiveCompleted -= OnAnyObjectiveProgress;
            manager.OnLevelPassed -= OnLevelPassed;
        }
        // Unsubscribe from all sequences
        foreach (var seq in _seqSubs)
            if (seq != null) seq.OnWrongInput -= OnSeqWrongInput;
        _seqSubs.Clear();

        _refreshDuringFlash = false;
    }

    void Update()
    {
        if (_refreshDuringFlash) _dirty = true;
        if (_dirty) { _dirty = false; Refresh(); }
    }

    void OnAnyObjectiveProgress(ObjectiveRuntime _)
    {
        // Make sure we’re subscribed to any late-added sequences
        foreach (var o in manager.Active) TrySubscribeSequence(o);
        _dirty = true;
    }

    void OnLevelPassed()
    {
        _dirty = true;
    }

    void TrySubscribeSequence(ObjectiveRuntime o)
    {
        if (o is CodeSequenceObjective seq && !_seqSubs.Contains(seq))
        {
            _seqSubs.Add(seq);
            seq.OnWrongInput += OnSeqWrongInput;
        }
    }

    void OnSeqWrongInput()
    {
        // HUD might be disabled/destroyed between event scheduling and invoke
        if (!this || !isActiveAndEnabled) return;

        StartCoroutine(Shake(0.25f, 8f));

        // Make sure red doesn’t stick: refresh every frame until the flash elapses
        _refreshDuringFlash = true;
        StartCoroutine(StopFlashRefreshAfter(0.5f)); // a bit longer than wrongFlashDuration
        _dirty = true;
    }

    IEnumerator StopFlashRefreshAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        _refreshDuringFlash = false;
        _dirty = true; // one last redraw to clear red
    }

    IEnumerator Shake(float duration, float magnitude)
    {
        if (!_rt) yield break;

        Vector2 start = _rt.anchoredPosition;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / duration;
            float x = (Random.value * 2f - 1f) * magnitude * k;
            float y = (Random.value * 2f - 1f) * (magnitude * 0.6f) * k;
            _rt.anchoredPosition = start + new Vector2(x, y);
            yield return null;
        }
        _rt.anchoredPosition = start;
    }

    void Refresh()
    {
        if (!manager || !text) return;

        int required = (manager.level && (manager.level.requiredObjectives <= 0 ||
                       manager.level.requiredObjectives > manager.level.objectives.Length))
                       ? manager.level.objectives.Length
                       : manager.level.requiredObjectives;

        var sb = new StringBuilder();
        sb.AppendLine($"Objectives ({manager.CompletedCount}/{required})");

        foreach (var o in manager.Active)
        {
            if (!o.Data.showInHud) continue;

            string line;

            if (o is CodeSequenceObjective seq)
            {
                line = $"{o.Data.title}: ";

                int len = seq.Sequence?.Count ?? 0;
                int idx = Mathf.Clamp(seq.Index, 0, len);
                bool flashingRed = Time.time < seq.wrongFlashUntil;

                var digits = new StringBuilder(len * 6);
                for (int i = 0; i < len; i++)
                {
                    string d = (seq.Sequence[i] % 10).ToString();

                    if (flashingRed)
                        digits.Append("<color=#FF6A6A>").Append(d).Append("</color>");
                    else if (i < idx)
                        digits.Append("<color=#89FF7A>").Append(d).Append("</color>");
                    else
                        digits.Append(d);
                }
                line += digits.ToString();

                // If the whole objective is finished, color the entire line green
                if (o.IsCompleted && !flashingRed)
                    line = $"<color=#89FF7A>{line}</color>";
            }
            else if (o is SurviveObjective)
            {
                var s = (SurviveObjectiveSO)o.Data;
                int target = Mathf.Max(1, Mathf.RoundToInt(s.seconds));
                int cur = Mathf.FloorToInt(Mathf.Min(o.Current, target));
                line = $"{o.Data.title}: {cur}/{target}s";
                if (o.IsCompleted) line = $"<color=#89FF7A>{line}</color>";
            }
            else
            {
                // counter-style (kill/jump/slide) – show over-target numbers
                if (o.Data.targetCount > 0)
                    line = $"{o.Data.title}: {o.Current}/{o.Data.targetCount}";
                else
                    line = o.Data.title;
                if (o.IsCompleted) line = $"<color=#89FF7A>{line}</color>";
            }

            sb.AppendLine(line);
        }

        // TMP_Text always supports rich text; property is 'richText' (default true). No need to set.
        text.text = sb.ToString();
    }
}
