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
		/// 取视图根，没有就创建并打开
		/// </summary>
		public static async TreeTask<ViewRoot> GetRoot(this ViewManager self)
		{
			await self.TreeTaskCompleted();
			if (self.root == null)
			{
				self.AddView(out self.root);
				await self.root.OnOpen();
			}
			return self.root;
		}

		/// <summary>
		/// 添加总层。同一类型再加一次，返回已经有的那份。
		/// </summary>
		public static async TreeTask<T> AddLayer<T>(this ViewManager self)
			where T : ViewRootLayer
		{
			ViewRoot root = await self.GetRoot();
			return await root.AddLayer<T>();
		}

		/// <summary>
		/// 按类型取已经添加的层。总层和子层都从管理器上的字典取。
		/// </summary>
		public static async TreeTask<T> GetLayer<T>(this ViewManager self)
			where T : ViewLayer
		{
			await self.TreeTaskCompleted();
			if (!TryGetLayer(self, self.TypeToCode<T>(), out ViewLayer layer))
				throw new Exception($"{typeof(T).Name} 还没有添加");
			return (T)layer;
		}

		/// <summary>
		/// 注册结构层。同类型再注册一次，字典改记这一份。
		/// </summary>
		internal static void RegisterLayer(this ViewManager self, ViewRootLayer layer)
		{
			if (self?.LayerDict == null || layer == null) return;
			self.LayerDict[layer.Type] = new NodeRef<ViewLayer>(layer);
		}

		/// <summary>
		/// 注销结构层。字典里记的不是这个层时不动，后挂上的同类型层留着。
		/// </summary>
		internal static void UnregisterLayer(this ViewManager self, ViewRootLayer layer)
		{
			if (self?.LayerDict == null || layer == null) return;
			if (!self.LayerDict.TryGetValue(layer.Type, out NodeRef<ViewLayer> nodeRef)) return;
			if (nodeRef.Value != layer) return;
			self.LayerDict.Remove(layer.Type);
		}

		/// <summary>
		/// 按类型码取层。引用已经空了就摘掉这个键。
		/// </summary>
		internal static bool TryGetLayer(ViewManager self, long typeCode, out ViewLayer layer)
		{
			layer = null;
			if (self.LayerDict == null) return false;
			if (!self.LayerDict.TryGetValue(typeCode, out NodeRef<ViewLayer> nodeRef)) return false;
			if (nodeRef.IsNull || nodeRef.Value.IsDisposed)
			{
				self.LayerDict.Remove(typeCode);
				return false;
			}

			layer = nodeRef.Value;
			return true;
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
