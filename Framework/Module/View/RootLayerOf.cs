/****************************************

* 作者： 闪电黑客
* 日期： 2026/12/11

* 描述： 窗口所属结构层。打开前按窗口类型取层类型码，不创建窗口。

*/

namespace WorldTree
{
	/// <summary>
	/// 结构层类型码法则的标记。ViewManager 声明一次，就能挂上各个窗口的 <see cref="RootLayerOf{T}"/>。
	/// </summary>
	public interface IRootLayerOf : IRule { }

	/// <summary>
	/// 窗口所属结构层的类型码。按窗口类型调用，窗口参数传空。
	/// </summary>
	/// <remarks>实现里不要读窗口参数。它只用来区分是哪扇窗口。</remarks>
	public interface RootLayerOf<T> : ICallRule<T, long>, IRootLayerOf, ISourceGeneratorIgnore
		where T : ViewForm
	{
	}

	/// <summary>
	/// 窗口到结构层的映射基类。业务侧继承它，声明窗口挂在哪一层。
	/// </summary>
	/// <remarks>实现里不要读窗口参数。它只用来区分是哪扇窗口。</remarks>
	public abstract class RootLayerOfTag<V, Layer> : CallRule<ViewManager, RootLayerOf<V>, V, long>
		where V : ViewForm
		where Layer : ViewRootLayer
	{
		protected override long Execute(ViewManager self, V arg1)
		{
			return TypeInfo<Layer>.Code;
		}
	}
}
