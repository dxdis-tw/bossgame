using UnityEngine;

// 12-06 A：二階段轉場的過場演出（DuelCinematic）用。另外開一個檔案，不改 D 的 DuelSwordRig.cs。
internal sealed partial class DuelSwordRig
{
    /// <summary>Boss 身體（actor）和手套（glove）現在的顏色。過場開始時記下來，結束時還原成這個</summary>
    public (Color actor, Color glove) BodyColors =>
        (actor ? actor.color : Color.white, glove ? glove.color : Color.white);

    /// <summary>改 Boss 身體和手套的顏色（過場中變暗、被月光照亮）。劍、插在地上的劍不受影響</summary>
    public void SetBodyColors(Color actorColor, Color gloveColor)
    {
        if (actor) actor.color = actorColor;
        if (glove) glove.color = gloveColor;
    }
}
