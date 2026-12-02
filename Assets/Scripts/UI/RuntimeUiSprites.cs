using UnityEngine;

[CreateAssetMenu(menuName = "CrazyBall/Runtime UI Sprites")]
public class RuntimeUiSprites : ScriptableObject
{
    public Sprite panel;
    public Sprite yesButton;
    public Sprite noButton;
    public Sprite loadingBarBackground;
    public Sprite loadingBarFill;

    public static RuntimeUiSprites Load()
    {
        return Resources.Load<RuntimeUiSprites>("UI/RuntimeUiSprites");
    }
}
