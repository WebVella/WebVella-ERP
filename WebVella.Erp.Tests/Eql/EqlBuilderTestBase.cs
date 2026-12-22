using System.Text.RegularExpressions;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

/// <summary>
/// Base class for the EQL to SQL tests. It seeds the library metadata cache with the
/// in-memory <see cref="EqlTestModel"/> before every test and clears it afterwards, so
/// <see cref="EqlBuilder"/> never touches PostgreSQL.
/// </summary>
public abstract class EqlBuilderTestBase : IDisposable
{
	protected EqlBuilderTestBase()
	{
		EqlMetadataCache.SetEntities(EqlTestModel.BuildEntities());
		EqlMetadataCache.SetRelations(EqlTestModel.BuildRelations());
	}

	public void Dispose()
	{
		EqlMetadataCache.Clear();
	}

	protected static EqlBuildResult Build(string eql, EqlSettings? settings = null, params EqlParameter[] parameters)
	{
		List<EqlParameter>? parameterList = parameters.Length > 0 ? parameters.ToList() : null;
		return new EqlBuilder(eql, null, settings).Build(parameterList);
	}

	protected static EqlParameter Param(string name, object value)
	{
		return new EqlParameter(name, value);
	}

	/// <summary>
	/// Collapses every run of whitespace into a single space so assertions can focus on
	/// the generated SQL tokens instead of on indentation.
	/// </summary>
	protected static string Normalize(string? sql)
	{
		if (string.IsNullOrEmpty(sql))
			return string.Empty;

		return Regex.Replace(sql, @"\s+", " ").Trim();
	}
}