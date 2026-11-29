using UnityEngine;

[CreateAssetMenu(fileName = "EnemySpecialAction", menuName = "Enemy/Action/Special")]
public sealed class EnemySpecialAction : EnemyAction
{
    [SerializeField, TextArea] private string description;

    public override string GetActionDescription() => description;

    internal override string Preview(EnemyActionPreviewContext context)
    {
        context.AddIntent(description);
        return "?";
    }

    public override void Execute(BattleManager battle) { }
}
