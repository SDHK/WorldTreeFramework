/****************************************

* 作者： 闪电黑客
* 日期： 2025/10/16

* 描述： 视图主体、视图组件与容器。

*/

namespace WorldTree
{
	/// <summary>
	/// 容器级 ViewWidget：能承载子级视图
	/// </summary>
	public abstract class ViewContainer : View
	{

	}

	/// <summary>
	/// 视图主体：能承载组件
	/// </summary>
	public abstract class ViewObject : View
	{

	}

	/// <summary>
	/// 界面：有自身表现的视图
	/// </summary>
	public abstract class ViewForm : ViewObject
	{

	}


}
