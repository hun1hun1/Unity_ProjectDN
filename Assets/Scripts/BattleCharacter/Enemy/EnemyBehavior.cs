using System;
using UnityEngine;

public enum EnemyActionSelectionMode
{
    Sequential = 0,
    RandomNoThreeConsecutive = 1
}

[CreateAssetMenu(
    fileName = "EnemyBehavior",
    menuName = "Enemy/Behavior")]
public class EnemyBehavior : ScriptableObject
{
    [SerializeField]
    private EnemyAction[] actions;

    [SerializeField]
    [Tooltip("Sequential repeats the list in order. Random mode prevents three consecutive uses of the same action asset.")]
    private EnemyActionSelectionMode selectionMode;

    [SerializeField] private float[] actionWeights;
    [SerializeField] private EnemyHealthPhase healthPhase;

    public EnemyActionSelectionMode SelectionMode => selectionMode;
    internal EnemyHealthPhase HealthPhase => healthPhase;
    internal bool HasWeights => actionWeights != null && actionWeights.Length > 0;
    internal float GetWeight(int index) => HasWeights ? actionWeights[index] : 1;

    public void Validate()
    {
        if (!Enum.IsDefined(typeof(EnemyActionSelectionMode), selectionMode))
            throw new InvalidOperationException($"Behavior '{name}' has an unsupported selection mode.");
        healthPhase?.Validate();
        if (actions != null)
            foreach (EnemyAction action in actions)
            {
                if (action == null) continue;
                action.Validate();
                if (action.FollowUp != null && (selectionMode == EnemyActionSelectionMode.Sequential ||
                    Array.IndexOf(actions, action.FollowUp) < 0))
                    throw new InvalidOperationException($"Follow-up of '{action.name}' must belong to the same random behavior.");
            }
        if (selectionMode == EnemyActionSelectionMode.Sequential) return;

        if (HasWeights && actionWeights.Length != GetActionCount())
            throw new InvalidOperationException($"Behavior '{name}' needs one weight per action.");
        var candidates = new System.Collections.Generic.HashSet<EnemyAction>();
        for (int i = 0; i < GetActionCount(); i++)
        {
            float weight = GetWeight(i);
            if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0)
                throw new InvalidOperationException($"Behavior '{name}' needs finite, non-negative weights.");
            if (weight > 0 && actions[i] != null) candidates.Add(actions[i]);
        }
        if (candidates.Count < 2)
            throw new InvalidOperationException($"Behavior '{name}' needs at least two distinct non-null actions in random mode.");
    }

    public EnemyAction GetAction(int index)
    {
        if (actions == null || actions.Length == 0)
            return null;

        if (index < 0 || index >= actions.Length)
            return null;

        return actions[index];
    }

    public int GetActionCount()
    {
        return actions != null ? actions.Length : 0;
    }
}
