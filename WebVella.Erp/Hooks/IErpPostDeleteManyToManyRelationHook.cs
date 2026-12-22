using System;

namespace WebVella.Erp.Hooks
{
	[Hook("Provide hook for point in code after a NN relation record is deleted.")]
	public interface IErpPostDeleteManyToManyRelationHook
	{
		void OnPostDelete(string relationName, Guid? originId, Guid? targetId );
	}
}
