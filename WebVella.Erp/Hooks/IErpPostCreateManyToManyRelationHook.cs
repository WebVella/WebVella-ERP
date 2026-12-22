using System;

namespace WebVella.Erp.Hooks
{
	[Hook("Provide hook for point in code after a NN relation record between 2 entity records is created.")]
	public interface IErpPostCreateManyToManyRelationHook
	{
		void OnPostCreate(string relationName, Guid originId, Guid targetId );
	}
}
