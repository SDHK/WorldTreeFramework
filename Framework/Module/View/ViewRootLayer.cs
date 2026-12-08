namespace WorldTree
{
	/// <summary>
	/// 根上的总分层。每个总分层写成一个子类，用类型区分。
	/// 挂在 ViewRoot 下。页面不直接打开在这里，具体层再挂到对应的子类上。
	/// </summary>
	public abstract class ViewRootLayer : ViewLayer
		, ViewOf<ViewRoot>
	{
	}
}
