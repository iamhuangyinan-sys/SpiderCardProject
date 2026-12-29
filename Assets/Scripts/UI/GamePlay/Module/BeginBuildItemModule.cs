using Framework.UI;

public partial class BeginBuildItemModule : BaseModule
{
    private UIFeedbackController feedback;
    private string imagePath;

    public void SetImage(string imageName)
    {
        feedback?.ResetFeedback();
        CardBuildImageHelper.Set(comps.imgCardVisual, imageName, ref imagePath);
    }

    protected override void OnBind()
    {
        feedback = GetComponent<UIFeedbackController>();
    }

    protected override void OnUnBind()
    {
        CardBuildImageHelper.Set(comps.imgCardVisual, null, ref imagePath);
    }
}
