using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Eql;

/// <summary>
/// A small in-memory entity/relation model used to drive <see cref="Eql.EqlBuilder"/>
/// without a database. Entity and relation identifiers are fixed so the generated SQL
/// is stable; field identifiers only need to be unique inside the model.
/// </summary>
internal static class EqlTestModel
{
	public static readonly Guid BookEntityId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
	public static readonly Guid AuthorEntityId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
	public static readonly Guid BookAuthorRelationId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");

	private static int _nextFieldId;

	public static List<Entity> BuildEntities()
	{
		_nextFieldId = 0;

		Entity book = new Entity
		{
			Id = BookEntityId,
			Name = "book",
			Label = "Book",
			Fields = new List<Field>
			{
				new GuidField { Id = NextFieldId(), Name = "id" },
				new TextField { Id = NextFieldId(), Name = "title" },
				new NumberField { Id = NextFieldId(), Name = "price" },
				new CheckboxField { Id = NextFieldId(), Name = "active" },
				new MultiSelectField { Id = NextFieldId(), Name = "tags" },
				new DateTimeField { Id = NextFieldId(), Name = "published_on" }
			}
		};

		Entity author = new Entity
		{
			Id = AuthorEntityId,
			Name = "author",
			Label = "Author",
			Fields = new List<Field>
			{
				new GuidField { Id = NextFieldId(), Name = "id" },
				new TextField { Id = NextFieldId(), Name = "name" }
			}
		};

		return new List<Entity> { book, author };
	}

	public static List<EntityRelation> BuildRelations()
	{
		return new List<EntityRelation>
		{
			new EntityRelation
			{
				Id = BookAuthorRelationId,
				Name = "book_author",
				Label = "Book author",
				RelationType = EntityRelationType.OneToMany,
				OriginEntityId = AuthorEntityId,
				OriginFieldName = "id",
				OriginEntityName = "author",
				TargetEntityId = BookEntityId,
				TargetFieldName = "author_id",
				TargetEntityName = "book"
			}
		};
	}

	public static Entity Book() => BuildEntities().First(x => x.Name == "book");

	private static Guid NextFieldId()
	{
		_nextFieldId++;
		return Guid.Parse($"cccccccc-0000-0000-0000-{_nextFieldId:D12}");
	}
}