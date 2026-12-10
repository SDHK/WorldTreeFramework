using System;

namespace WorldTree
{
	/// <summary>
	/// 视图根：只挂在 ViewManager 下。总层由外面按类型添加，打开根时不创建层。
	/// </summary>
	public class ViewRoot : ViewObject
		, ViewOf<ViewManager>
	{
		/// <summary>
		/// 直接挂在根上的总层。类型码 → 节点。子层不在这里。
		/// </summary>
		public UnitDictionary<long, NodeRef<ViewLayer>> LayerDict;
	}

	public static class ViewRootRule
	{
		/// <summary>
		/// 挂上树时取总层字典。
		/// </summary>
		class Add : AddRule<ViewRoot>
		{
			protected override void Execute(ViewRoot self)
			{
				self.World.PoolGetUnit(out self.LayerDict);
			}
		}

		/// <summary>
		/// 关闭时放下层引用。管理器里的层也一起清掉。节点仍挂在 ViewBranch 上，随后由 RemoveAllView 回收。
		/// </summary>
		class Close : CloseRule<ViewRoot>
		{
			protected override void Execute(ViewRoot self)
			{
				self.LayerDict?.Clear();
				self.ViewManager?.LayerDict?.Clear();
			}
		}

		/// <summary>
		/// 释放根上的层字典。
		/// </summary>
		class Remove : RemoveRule<ViewRoot>
		{
			protected override void Execute(ViewRoot self)
			{
				self.LayerDict?.Dispose();
				self.LayerDict = null;
			}
		}

		/// <summary>
		/// 添加总层。同一类型再加一次，返回已经有的那份。
		/// </summary>
		public static async TreeTask<T> AddLayer<T>(this ViewRoot self)
			where T : ViewRootLayer
		{
			await self.TreeTaskCompleted();
			ViewManager manager = self.ViewManager;
			if (manager == null) throw new Exception("ViewRoot 不在 ViewManager 下");
			long typeCode = self.TypeToCode<T>();
			if (ViewManagerRule.TryGetLayer(manager, typeCode, out ViewLayer existing)) return (T)existing;

			byte order = NextRootOrder(self);
			self.AddView(out T layer);
			layer.Layer = order;
			self.LayerDict[typeCode] = new NodeRef<ViewLayer>(layer);
			await layer.OnOpen();
			return layer;
		}

		/// <summary>
		/// 下一个总层排序号。根上最多 8 个。
		/// </summary>
		private static byte NextRootOrder(ViewRoot self)
		{
			int count = 0;
			foreach (var pair in self.LayerDict)
			{
				NodeRef<ViewLayer> nodeRef = pair.Value;
				if (nodeRef.IsNull || nodeRef.Value.IsDisposed) continue;
				count++;
			}

			if (count >= 8) throw new Exception("根上的总层最多 8 个");
			return (byte)count;
		}
	}
}
