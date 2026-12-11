/****************************************

* 作者： 闪电黑客
* 日期： 2026/12/11

* 描述： 窗口所属结构层。打开前按窗口类型取层类型码，不创建窗口。

*/

using System;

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
	public interface RootLayerOf<T> : ICallRule<T, long>, IRootLayerOf, IMethodRule
		where T : ViewForm
	{
	}

	/// <summary>
	/// 窗口所属结构层的类型码
	/// </summary>
	public abstract class RootLayerOfBase<T, Layer> : RootLayerOfRule<ViewManager, T>
		where T : ViewForm
	{
		protected override long Execute(ViewManager self, T arg1)
		{
			return TypeInfo<Layer>.Code;
		}
	}
	/// <summary>
	/// 按结构层法则挂上窗口，再由管理器打开。
	/// </summary>
	public static class ViewFormRule
	{
		/// <summary>
		/// 挂上窗口。TryCall <see cref="RootLayerOf{T}"/> 得到层，窗口参数传空。
		/// 这一层上已有同类型就返回原来那颗，没有才挂上。
		/// 没有这条法则，或层还没由根和总层打开时，返回 false。这里不创建层，也不打开窗口。
		/// </summary>
		public static bool TryAddView<T>(this INode self, out T view)
			where T : ViewForm
		{
			view = null;
			if (!self.World.TryGetComponent(out ViewManager manager)) return false;
			if (!TryGetLayer<T>(manager, out ViewLayer layer)) return false;

			layer.TryAddView(out view);
			return view != null;
		}

		/// <summary>
		/// 按法则挂上窗口再打开。还关着时写入 openMode；正在加载或已经打开时不再改它。
		/// 没有这条法则，或层还没登记时直接失败。
		/// </summary>
		public static async TreeTask Open<T>(this ViewManager self, long openMode = 0)
			where T : ViewForm
		{
			await self.TreeTaskCompleted();
			if (!self.TryAddView(out T view) || view.Parent is not ViewLayer layer)
				throw new Exception($"{typeof(T).Name} 不在层上");

			if (view.ViewState == ViewState.Close)
				view.OpenMode = openMode;

			await layer.OpenView(view.Type);
		}

		/// <summary>
		/// 按窗口类型的结构层法则取已经登记的层。
		/// </summary>
		private static bool TryGetLayer<T>(ViewManager manager, out ViewLayer layer)
			where T : ViewForm
		{
			layer = null;
			if (!NodeRuleHelper.TryCallRule(manager, default(RootLayerOf<T>), default(T), out long layerCode))
				return false;
			return ViewManagerRule.TryGetLayer(manager, layerCode, out layer);
		}
	}
}
