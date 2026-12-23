/****************************************

* 作者： 闪电黑客
* 日期： 2025/7/17 20:46

* 描述： 

*/
using System;

namespace WorldTree
{
	/// <summary>
	/// 视图管理器
	/// </summary>
	public class ViewManager : Node
		, ComponentOf<World>
		, AsComponentBranch
		, AsChildBranch
		, AsViewBranch
		, AsRule<Awake>
		, AsRule<IRootLayerOf>
	{
		/// <summary>
		/// 视图根（懒建）
		/// </summary>
		public ViewRoot root;

		/// <summary>
		/// 已添加的层。类型码 → 节点。总层和子层都在这里。
		/// </summary>
		public UnitDictionary<long, NodeRef<ViewLayer>> LayerDict;

		/// <summary>
		/// 取视图根，没有就创建并打开
		/// </summary>
		public async TreeTask<ViewRoot> GetRoot()
		{
			await this.TreeTaskCompleted();
			if (root == null)
			{
				this.AddView(out root);
				await root.OnOpen();
			}
			return root;
		}

		/// <summary>
		/// 添加总层。同一类型再加一次，返回已经有的那份。
		/// </summary>
		public async TreeTask<T> AddLayer<T>()
			where T : ViewRootLayer
		{
			ViewRoot root = await GetRoot();
			return await root.AddLayer<T>();
		}

		/// <summary>
		/// 按类型取已经添加的层。总层和子层都从管理器上的字典取。
		/// </summary>
		public async TreeTask<T> GetLayer<T>()
			where T : ViewLayer
		{
			await this.TreeTaskCompleted();
			if (!TryGetLayer(this.TypeToCode<T>(), out ViewLayer layer))
				throw new Exception($"{typeof(T).Name} 还没有添加");
			return (T)layer;
		}

		/// <summary>
		/// 按结构层法则挂上窗口。TryCall <see cref="RootLayerOf{T}"/> 得到层，窗口参数传空。
		/// 这一层上已有同类型就返回原来那颗，没有才挂上。
		/// 没有这条法则，或层还没由根和总层打开时，返回 false。这里不创建层，也不打开窗口。
		/// </summary>
		public bool TryAddView<T>(out T view)
			where T : ViewForm
		{
			view = null;
			if (!TryGetLayer<T>(out ViewLayer layer)) return false;

			layer.TryAddView(out view);
			return view != null;
		}

		/// <summary>
		/// 按法则挂上窗口再打开。还关着时写入 openMode；正在加载或已经打开时不再改它。
		/// 没有这条法则，或层还没登记时直接失败。
		/// </summary>
		public async TreeTask Open<T>(long openMode = 0)
			where T : ViewForm
		{
			await this.TreeTaskCompleted();
			if (!TryAddView(out T view) || view.Parent is not ViewLayer layer)
				throw new Exception($"{typeof(T).Name} 不在层上");

			if (view.ViewState == ViewState.Close)
				view.OpenMode = openMode;

			await layer.OpenView(view.Type);
		}

		/// <summary>
		/// 关闭已经挂在层上的窗口。窗口没挂上、已经关着或已释放都静默返回。
		/// </summary>
		public async TreeTask Close<T>()
			where T : ViewForm
		{
			await this.TreeTaskCompleted();
			if (!TryGetLayer<T>(out ViewLayer layer)) return;
			await layer.CloseView(this.TypeToCode<T>());
		}

		/// <summary>
		/// 注册结构层。同类型再注册一次，字典改记这一份。
		/// </summary>
		internal void RegisterLayer(ViewRootLayer layer)
		{
			if (LayerDict == null || layer == null) return;
			LayerDict[layer.Type] = new NodeRef<ViewLayer>(layer);
		}

		/// <summary>
		/// 注销结构层。字典里记的不是这个层时不动，后挂上的同类型层留着。
		/// </summary>
		internal void UnregisterLayer(ViewRootLayer layer)
		{
			if (LayerDict == null || layer == null) return;
			if (!LayerDict.TryGetValue(layer.Type, out NodeRef<ViewLayer> nodeRef)) return;
			if (nodeRef.Value != layer) return;
			LayerDict.Remove(layer.Type);
		}

		/// <summary>
		/// 按类型码取层。引用已经空了就摘掉这个键。
		/// </summary>
		internal bool TryGetLayer(long typeCode, out ViewLayer layer)
		{
			layer = null;
			if (LayerDict == null) return false;
			if (!LayerDict.TryGetValue(typeCode, out NodeRef<ViewLayer> nodeRef)) return false;
			if (nodeRef.IsNull || nodeRef.Value.IsDisposed)
			{
				LayerDict.Remove(typeCode);
				return false;
			}

			layer = nodeRef.Value;
			return true;
		}

		/// <summary>
		/// 按窗口类型的结构层法则取已经登记的层。
		/// </summary>
		private bool TryGetLayer<T>(out ViewLayer layer)
			where T : ViewForm
		{
			layer = null;
			if (!NodeRuleHelper.TryCallRule(this, default(RootLayerOf<T>), default(T), out long layerCode))
				return false;
			return TryGetLayer(layerCode, out layer);
		}
	}

	public static class ViewManagerRule
	{
		/// <summary>
		/// 挂上树时取层字典。总层和子层都记在这里。
		/// </summary>
		class Add : AddRule<ViewManager>
		{
			protected override void Execute(ViewManager self)
			{
				self.World.PoolGetUnit(out self.LayerDict);
			}
		}

		/// <summary>
		/// 释放管理器上的层字典。
		/// </summary>
		class Remove : RemoveRule<ViewManager>
		{
			protected override void Execute(ViewManager self)
			{
				self.LayerDict?.Dispose();
				self.LayerDict = null;
			}
		}

		/// <summary>
		/// 窗口业务里挂上另一扇窗口。转到管理器。
		/// </summary>
		public static bool TryAddView<T>(this View self, out T view)
			where T : ViewForm
		{
			view = null;
			return self.ViewManager != null && self.ViewManager.TryAddView(out view);
		}

		/// <summary>
		/// 窗口业务里打开另一扇窗口。转到管理器。
		/// </summary>
		public static TreeTask Open<T>(this View self, long openMode = 0)
			where T : ViewForm
		{
			return self.ViewManager.Open<T>(openMode);
		}

		/// <summary>
		/// 窗口业务里关闭另一扇窗口。转到管理器。
		/// </summary>
		public static TreeTask Close<T>(this View self)
			where T : ViewForm
		{
			return self.ViewManager.Close<T>();
		}

		/// <summary>
		/// 添加显示子视图
		/// </summary>
		public static V AddSubView<V>(this View self, out V subView)
			where V : View
		{
			return self.AddView(out subView);
		}

		/// <summary>
		/// 添加显示子视图
		/// </summary>
		public static View AddSubView(this View self, Type viewType, out View subView)
		{
			subView = null;
			if (!self.IsOpen) return null;
			subView = self.World.PoolGetNode(viewType) as View;
			NodeBranchHelper.AddNodeToTree(self, default(ViewBranch), subView.Id, subView);
			return subView;
		}
	}
}
