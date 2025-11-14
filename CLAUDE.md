# CLAUDE.md - AI Assistant Guide for Tools Repository

## Repository Overview

**Project Name:** Tools
**Type:** C# Class Library (.NET Framework 4.5.2)
**Purpose:** Database Access Layer (DAL) utility library providing simplified ADO.NET operations
**Primary Language:** C#
**Created:** 2017
**Target:** Reusable library (DLL) for .NET applications

This repository contains a lightweight database access framework that abstracts ADO.NET operations, supports multiple database providers through the factory pattern, and provides convenient extension methods for data access and date formatting.

## Project Structure

```
/home/user/Tools/
├── Tools.sln                      # Visual Studio 2014 solution file
└── Tools/
    ├── Tools.csproj               # .NET Framework 4.5.2 class library project
    ├── DbCmd.cs                   # Abstract base class for database operations
    ├── SqlCmd.cs                  # SQL Server implementation of DbCmd
    ├── DbCmdExtension.cs          # Extension methods for DbDataReader
    ├── System.cs                  # DateTime extension methods
    └── Properties/
        └── AssemblyInfo.cs        # Assembly metadata (includes Chinese comments)
```

## Key Components

### 1. DbCmd.cs (130 lines)
**Location:** `Tools/Tools/DbCmd.cs`
**Type:** Abstract base class
**Namespace:** `Tools`

**Purpose:** Core database abstraction layer using the Factory and Template Method patterns.

**Key Responsibilities:**
- Connection management (open/close)
- Command preparation and execution
- Transaction support
- Provider-agnostic database operations

**Public Methods:**
- `ExecuteNonQuery(string sql, CommandType cmdType, bool isTransaction, params DbParameter[] dbParams)` - For INSERT/UPDATE/DELETE
- `ExecuteScalar(string sql, CommandType cmdType, params DbParameter[] dbParams)` - Returns single value
- `ExecuteDataTable(string sql, CommandType cmdType, params DbParameter[] dbParams)` - Returns disconnected DataTable
- `ExecuteReader(string sql, CommandType cmdType, params DbParameter[] dbParams)` - Returns forward-only DbDataReader

**Abstract Property:**
- `dbProvierFactory` - Must be implemented by derived classes to specify database provider

**Critical Bug (Line 38):**
```csharp
// INCORRECT: CloseConn() calls Open instead of Close
private void CloseConn()
{
    if (sqc != null && sqc.State != ConnectionState.Closed)
        sqc.Open(); // BUG: Should be sqc.Close()
}
```

### 2. SqlCmd.cs (17 lines)
**Location:** `Tools/Tools/SqlCmd.cs`
**Type:** Concrete implementation
**Namespace:** `Tools`

**Purpose:** SQL Server-specific implementation of DbCmd.

**Implementation:**
```csharp
public class SqlCmd : DbCmd
{
    public override DbProviderFactory dbProvierFactory
    {
        get { return SqlClientFactory.Instance; }
    }
}
```

**Usage:** This is the primary class for SQL Server database operations.

### 3. DbCmdExtension.cs (33 lines)
**Location:** `Tools/Tools/DbCmdExtension.cs`
**Type:** Static extension class
**Namespace:** `Tools`

**Purpose:** Extends `DbDataReader` with column-name-based access methods.

**Provided Extensions (14 methods):**
- `GetChar(string columnName)`
- `GetString(string columnName)`
- `GetInt16/32/64(string columnName)`
- `GetDecimal/Double/Float(string columnName)`
- `GetBoolean(string columnName)`
- `GetGuid(string columnName)`
- `GetDateTime(string columnName)`
- `GetData(string columnName)`
- `GetStream(string columnName)`
- `GetName(string columnName)`
- `IsDBNull(string columnName)`

**Benefits:**
- More readable code (use names instead of ordinal positions)
- Less error-prone
- Cleaner syntax

### 4. System.cs (12 lines)
**Location:** `Tools/Tools/System.cs`
**Type:** Static extension class
**Namespace:** `System`

**Purpose:** DateTime formatting helpers.

**Note:** Class has typo - named `DataTimeExtension` instead of `DateTimeExtension`

**Provided Extensions (3 methods):**
- `ToDateTimeFormat()` → `"yyyy-MM-dd HH:mm:ss.fff"`
- `ToDateFormat()` → `"yyyy-MM-dd"` (ISO 8601)
- `ToTimeFormat()` → `"HH:mm:ss.fff"` (24-hour format)

## Design Patterns & Architecture

### Factory Pattern
- Uses `DbProviderFactory` for database provider abstraction
- Allows switching between SQL Server, Oracle, MySQL, etc. by creating new derived classes
- Currently implemented: `SqlCmd` for SQL Server

### Template Method Pattern
- `DbCmd` defines the template for all database operations
- Derived classes provide specific factory implementations
- Consistent API across different database providers

### Extension Methods Pattern
- Enhances existing .NET types without modification
- Follows C# best practices (static class, static methods, `this` modifier)

### Repository/Data Access Layer Pattern
- Encapsulates all database operations
- Provides consistent CRUD interface
- Manages database resources

## Code Conventions

### Naming Conventions
- **Classes:** PascalCase (`DbCmd`, `SqlCmd`, `DbCmdExtension`)
- **Methods:** PascalCase (`ExecuteNonQuery`, `GetString`)
- **Parameters:** camelCase (`cmdType`, `dbParams`, `isTransaction`)
- **Private fields:** camelCase (`connStr`, `sqc`, `cmd`, `tran`)
- **Properties:** PascalCase (`dbProvierFactory`)

### Comments
- Minimal inline documentation
- Some Chinese comments in `AssemblyInfo.cs`
- Self-documenting method names preferred

### Resource Management
- Manual connection management (no `using` statements currently)
- Try-catch blocks with cleanup in catch
- Connection reuse when possible

## Dependencies

### .NET Framework References
- `System` - Core types
- `System.Configuration` - Connection string reading
- `System.Core` - LINQ and extension methods
- `System.Data` - ADO.NET core classes
- `System.Data.SqlClient` - SQL Server provider
- `System.Data.DataSetExtensions` - DataSet LINQ
- `System.Xml.Linq` - XML processing
- `System.Net.Http` - HTTP client (referenced but unused)
- `Microsoft.CSharp` - C# specific features

### External Dependencies
**None** - Uses only .NET Framework libraries (no NuGet packages)

## Configuration

### Connection Strings
The library reads the **first connection string** from `app.config` or `web.config`:

```xml
<configuration>
  <connectionStrings>
    <add name="DefaultConnection"
         connectionString="Server=.;Database=MyDB;Integrated Security=true;"
         providerName="System.Data.SqlClient"/>
  </connectionStrings>
</configuration>
```

**Note:** Hard-coded to use `ConfigurationManager.ConnectionStrings[0]` - assumes first connection string exists.

## Known Issues & Bugs

### Critical Bugs
1. **DbCmd.cs:38** - `CloseConn()` method calls `sqc.Open()` instead of `sqc.Close()`
   ```csharp
   // FIX REQUIRED
   private void CloseConn()
   {
       if (sqc != null && sqc.State != ConnectionState.Closed)
           sqc.Close(); // Changed from sqc.Open()
   }
   ```

2. **Typo** - `DataTimeExtension` should be `DateTimeExtension` in System.cs

### Potential Issues
1. **Connection Leak in ExecuteReader:** Closes connection before returning reader, which will cause the reader to fail
2. **No `using` statements:** Should use IDisposable pattern for automatic resource cleanup
3. **Transaction handling:** No visible commit/rollback logic in ExecuteNonQuery
4. **No async support:** All operations are synchronous (consider adding async/await)
5. **Hard-coded connection string index:** Assumes `[0]` exists, will throw if no connection strings configured
6. **Generic exceptions:** Could use more specific exception types

### Security Considerations
- ✅ Uses parameterized queries (prevents SQL injection)
- ❌ No connection string encryption visible
- ✅ No dynamic SQL concatenation

## Extension Points

### Adding New Database Providers

To add support for Oracle, MySQL, or other databases:

```csharp
// Example: Oracle implementation
public class OracleCmd : DbCmd
{
    public override DbProviderFactory dbProvierFactory
    {
        get { return OracleClientFactory.Instance; }
    }
}

// Example: MySQL implementation
public class MySqlCmd : DbCmd
{
    public override DbProviderFactory dbProvierFactory
    {
        get { return MySqlClientFactory.Instance; }
    }
}
```

### Adding New Extension Methods

Extend `DbCmdExtension.cs` or create new extension classes as needed:

```csharp
public static class DbCmdExtension
{
    // Add new type conversions
    public static byte[] GetBytes(this DbDataReader reader, string columnName)
    {
        int ordinal = reader.GetOrdinal(columnName);
        return (byte[])reader[ordinal];
    }
}
```

## Development Workflow

### Building the Project
```bash
# Using MSBuild (from Visual Studio Developer Command Prompt)
msbuild Tools.sln /p:Configuration=Release

# Or open in Visual Studio and build
```

### Creating a Release
1. Update version in `AssemblyInfo.cs`
2. Build in Release configuration
3. Output DLL: `Tools/Tools/bin/Release/Tools.dll`
4. Distribute DLL to consuming projects

### Testing
**Note:** No unit tests currently exist in the repository.

**Recommended Testing Approach:**
1. Create a separate test project (xUnit, NUnit, or MSTest)
2. Test each Execute method with various scenarios
3. Mock database connections for unit tests
4. Integration tests with actual SQL Server instance

## Common AI Assistant Tasks

### Task 1: Fix the CloseConn Bug
**File:** `Tools/Tools/DbCmd.cs:38`
```csharp
// Change from:
sqc.Open();
// To:
sqc.Close();
```

### Task 2: Fix the DateTime Extension Typo
**File:** `Tools/Tools/System.cs`
```csharp
// Change class name from:
public static class DataTimeExtension
// To:
public static class DateTimeExtension
```

### Task 3: Add Async Support
Add async versions of all Execute methods:
```csharp
public async Task<int> ExecuteNonQueryAsync(string sql, CommandType cmdType, bool isTransaction, params DbParameter[] dbParams)
public async Task<object> ExecuteScalarAsync(string sql, CommandType cmdType, params DbParameter[] dbParams)
public async Task<DataTable> ExecuteDataTableAsync(string sql, CommandType cmdType, params DbParameter[] dbParams)
public async Task<DbDataReader> ExecuteReaderAsync(string sql, CommandType cmdType, params DbParameter[] dbParams)
```

### Task 4: Implement Using Statements
Refactor connection management to use `using` statements for proper disposal:
```csharp
using (var connection = dbProvierFactory.CreateConnection())
{
    connection.ConnectionString = connStr;
    connection.Open();
    // Execute command
}
```

### Task 5: Add Exception Handling
Implement specific exception types and better error messages:
```csharp
catch (DbException dbEx)
{
    throw new InvalidOperationException($"Database operation failed: {dbEx.Message}", dbEx);
}
catch (ConfigurationException configEx)
{
    throw new InvalidOperationException("Connection string not configured", configEx);
}
```

### Task 6: Create Unit Tests
Create a test project with tests for:
- Each Execute method
- Extension methods
- Connection management
- Transaction handling
- Error scenarios

### Task 7: Add XML Documentation
Add XML documentation comments for IntelliSense:
```csharp
/// <summary>
/// Executes a SQL statement and returns the number of rows affected.
/// </summary>
/// <param name="sql">The SQL statement to execute</param>
/// <param name="cmdType">The type of command (Text or StoredProcedure)</param>
/// <param name="isTransaction">Whether to execute within a transaction</param>
/// <param name="dbParams">Optional parameters for the query</param>
/// <returns>The number of rows affected</returns>
public int ExecuteNonQuery(string sql, CommandType cmdType, bool isTransaction, params DbParameter[] dbParams)
```

## Usage Examples

### Example 1: Execute Non-Query with Transaction
```csharp
using Tools;
using System.Data;
using System.Data.SqlClient;

var db = new SqlCmd();

// Insert with transaction
var parameters = new SqlParameter[] {
    new SqlParameter("@Name", "John Doe"),
    new SqlParameter("@Email", "john@example.com")
};

int rowsAffected = db.ExecuteNonQuery(
    "INSERT INTO Users (Name, Email) VALUES (@Name, @Email)",
    CommandType.Text,
    isTransaction: true,
    parameters
);
```

### Example 2: Execute Scalar
```csharp
var db = new SqlCmd();

// Get count
object result = db.ExecuteScalar(
    "SELECT COUNT(*) FROM Users WHERE Active = @active",
    CommandType.Text,
    new SqlParameter("@active", true)
);

int userCount = Convert.ToInt32(result);
```

### Example 3: Execute DataTable
```csharp
var db = new SqlCmd();

DataTable users = db.ExecuteDataTable(
    "SELECT * FROM Users WHERE City = @city",
    CommandType.Text,
    new SqlParameter("@city", "London")
);

foreach (DataRow row in users.Rows)
{
    Console.WriteLine(row["Name"]);
}
```

### Example 4: Execute Reader with Extensions
```csharp
var db = new SqlCmd();

using (var reader = db.ExecuteReader(
    "SELECT Name, Email, CreatedDate FROM Users",
    CommandType.Text))
{
    while (reader.Read())
    {
        // Use extension methods for cleaner code
        string name = reader.GetString("Name");
        string email = reader.GetString("Email");
        DateTime created = reader.GetDateTime("CreatedDate");

        // Use DateTime extension
        string formattedDate = created.ToDateFormat(); // "2017-05-15"

        Console.WriteLine($"{name} ({email}) - Joined: {formattedDate}");
    }
}
```

### Example 5: Stored Procedure Execution
```csharp
var db = new SqlCmd();

var parameters = new SqlParameter[] {
    new SqlParameter("@UserId", 123),
    new SqlParameter("@StartDate", DateTime.Now.AddMonths(-1))
};

DataTable report = db.ExecuteDataTable(
    "sp_GetUserReport",
    CommandType.StoredProcedure,
    parameters
);
```

### Example 6: DateTime Formatting
```csharp
using System;

DateTime now = DateTime.Now;

string fullDateTime = now.ToDateTimeFormat(); // "2025-11-14 15:30:45.123"
string dateOnly = now.ToDateFormat();         // "2025-11-14"
string timeOnly = now.ToTimeFormat();         // "15:30:45.123"
```

## Git Workflow

### Current Branch
```
claude/claude-md-mhyf0dib0dlqykmh-01WivBdCB3fUBCyScqoaJUhv
```

### Recent Commits
```
f1675df - 1.SqlCmd>dbCmd 2.新增SqlCmd繼承dbCmd
b944780 - 1.新增SqlHelper
63f0412 - datatime
96603c7 - Merge branch 'master'
7e7b238 - delete
```

### Commit Message Conventions
Based on recent commits:
- Use numbered lists for multiple changes
- Mix of English and Chinese acceptable
- Short, descriptive messages
- Group related changes

### Making Changes
1. Always work on feature branches (prefixed with `claude/`)
2. Commit with clear, descriptive messages
3. Push with: `git push -u origin <branch-name>`
4. Retry on network failures with exponential backoff

## Best Practices for AI Assistants

### When Making Code Changes
1. **Always read files before editing** - Use the Read tool first
2. **Preserve exact formatting** - Match indentation (tabs vs spaces)
3. **Fix known bugs proactively** - Address the CloseConn bug when touching DbCmd.cs
4. **Add XML documentation** - Include `///` comments for public APIs
5. **Consider backward compatibility** - This is a library used by other projects
6. **Test implications** - Think about how changes affect consumers

### When Adding New Features
1. **Follow existing patterns** - Use established naming and structure
2. **Extend via inheritance** - Create new classes derived from DbCmd for new providers
3. **Use extension methods** - Add helpers in separate extension classes
4. **Maintain abstraction** - Keep provider-specific code in derived classes
5. **Document examples** - Update this file with usage examples

### When Fixing Bugs
1. **Verify the fix** - Read surrounding code for context
2. **Check for similar issues** - Look for the same pattern elsewhere
3. **Update documentation** - Remove from "Known Issues" section
4. **Consider root cause** - Is this a symptom of a larger design issue?

### When Refactoring
1. **Maintain API compatibility** - Don't break existing consumers
2. **Add obsolete attributes** - If deprecating methods
3. **Update all references** - Use IDE refactoring tools
4. **Test thoroughly** - Ensure no breaking changes

### Code Review Checklist
- [ ] No SQL injection vulnerabilities (always use parameters)
- [ ] Proper resource disposal (connections, readers, commands)
- [ ] Exception handling doesn't swallow errors
- [ ] Connection strings not hard-coded
- [ ] Parameters validated before use
- [ ] Transaction commit/rollback logic correct
- [ ] No connection leaks
- [ ] Async methods await properly (if applicable)

## Additional Resources

### .NET Framework Documentation
- [ADO.NET Overview](https://docs.microsoft.com/en-us/dotnet/framework/data/adonet/)
- [DbProviderFactory Class](https://docs.microsoft.com/en-us/dotnet/api/system.data.common.dbproviderfactory)
- [Extension Methods](https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)

### Design Patterns
- Factory Pattern
- Template Method Pattern
- Repository Pattern

## Version History

- **2017** - Initial creation
- **Latest** - Added SqlCmd, DateTime extensions, DbDataReader extensions

---

**Last Updated:** 2025-11-14
**Maintained By:** AI Assistant
**Repository:** /home/user/Tools
