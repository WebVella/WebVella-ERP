using WebVella.Erp.Api.Models;
using WebVella.Erp.Eql;
using WebVella.Erp.Hooks;

namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Hook implementations that record what they were called with, so a test can assert on the
/// arguments the manager passed rather than on side effects.
///
/// These carry no <see cref="HookAttachmentAttribute"/> on purpose. They are placed into the
/// registry directly by <see cref="HookTestBase.Seed"/>, and an attribute would make
/// <see cref="HookManager.RegisterHooks"/> pick them up during the assembly scan.
/// </summary>
public sealed class RecordingPreCreateRecordHook : IErpPreCreateRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public List<ErrorModel>? Errors { get; private set; }

	public void OnPreCreateRecord(string entityName, EntityRecord record, List<ErrorModel> errors)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
		Errors = errors;
	}
}

public sealed class RecordingPostCreateRecordHook : IErpPostCreateRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public void OnPostCreateRecord(string entityName, EntityRecord record)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
	}
}

public sealed class RecordingPreUpdateRecordHook : IErpPreUpdateRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public List<ErrorModel>? Errors { get; private set; }

	public void OnPreUpdateRecord(string entityName, EntityRecord record, List<ErrorModel> errors)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
		Errors = errors;
	}
}

public sealed class RecordingPostUpdateRecordHook : IErpPostUpdateRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public void OnPostUpdateRecord(string entityName, EntityRecord record)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
	}
}

public sealed class RecordingPreDeleteRecordHook : IErpPreDeleteRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public List<ErrorModel>? Errors { get; private set; }

	public void OnPreDeleteRecord(string entityName, EntityRecord record, List<ErrorModel> errors)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
		Errors = errors;
	}
}

public sealed class RecordingPostDeleteRecordHook : IErpPostDeleteRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EntityRecord? Record { get; private set; }

	public void OnPostDeleteRecord(string entityName, EntityRecord record)
	{
		CallCount++;
		EntityName = entityName;
		Record = record;
	}
}

public sealed class RecordingPreSearchRecordHook : IErpPreSearchRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public EqlSelectNode? Tree { get; private set; }

	public List<EqlError>? Errors { get; private set; }

	public void OnPreSearchRecord(string entityName, EqlSelectNode tree, List<EqlError> errors)
	{
		CallCount++;
		EntityName = entityName;
		Tree = tree;
		Errors = errors;
	}
}

public sealed class RecordingPostSearchRecordHook : IErpPostSearchRecordHook
{
	public int CallCount { get; private set; }

	public string? EntityName { get; private set; }

	public List<EntityRecord>? Records { get; private set; }

	public void OnPostSearchRecord(string entityName, List<EntityRecord> record)
	{
		CallCount++;
		EntityName = entityName;
		Records = record;
	}
}

public sealed class RecordingPreCreateManyToManyRelationHook : IErpPreCreateManyToManyRelationHook
{
	public int CallCount { get; private set; }

	public string? RelationName { get; private set; }

	public Guid OriginId { get; private set; }

	public Guid TargetId { get; private set; }

	public List<ErrorModel>? Errors { get; private set; }

	public void OnPreCreate(string relationName, Guid originId, Guid targetId, List<ErrorModel> errors)
	{
		CallCount++;
		RelationName = relationName;
		OriginId = originId;
		TargetId = targetId;
		Errors = errors;
	}
}

public sealed class RecordingPostCreateManyToManyRelationHook : IErpPostCreateManyToManyRelationHook
{
	public int CallCount { get; private set; }

	public string? RelationName { get; private set; }

	public Guid OriginId { get; private set; }

	public Guid TargetId { get; private set; }

	public void OnPostCreate(string relationName, Guid originId, Guid targetId)
	{
		CallCount++;
		RelationName = relationName;
		OriginId = originId;
		TargetId = targetId;
	}
}

public sealed class RecordingPreDeleteManyToManyRelationHook : IErpPreDeleteManyToManyRelationHook
{
	public int CallCount { get; private set; }

	public string? RelationName { get; private set; }

	public Guid? OriginId { get; private set; }

	public Guid? TargetId { get; private set; }

	public List<ErrorModel>? Errors { get; private set; }

	public void OnPreDelete(string relationName, Guid? originId, Guid? targetId, List<ErrorModel> errors)
	{
		CallCount++;
		RelationName = relationName;
		OriginId = originId;
		TargetId = targetId;
		Errors = errors;
	}
}

public sealed class RecordingPostDeleteManyToManyRelationHook : IErpPostDeleteManyToManyRelationHook
{
	public int CallCount { get; private set; }

	public string? RelationName { get; private set; }

	public Guid? OriginId { get; private set; }

	public Guid? TargetId { get; private set; }

	public void OnPostDelete(string relationName, Guid? originId, Guid? targetId)
	{
		CallCount++;
		RelationName = relationName;
		OriginId = originId;
		TargetId = targetId;
	}
}