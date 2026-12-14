
namespace FrameWork.UI
{
    public class ViewInfo
    {
        public string ViewId;
        public ViewType ViewType;
        public ViewContextData ContextData;
        public ViewBase ViewBase;
        internal bool Suspended;
        public bool isClose = false;
    }
}
