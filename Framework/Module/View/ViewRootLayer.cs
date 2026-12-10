namespace WorldTree
{
	/// <summary>
	/// 全局结构层。根上的一层当总层，下面的子层、孙层用这一层的添加和打开。
	/// 每个结构层写成一个子类，用类型区分。挂上父级时注册到管理器。
	/// </summary>
	public abstract class ViewRootLayer : ViewLayer
		, ViewOf<ViewRoot>
	{
	}
}
