# SQL Injection Prevention in .NET

Tags: security, sql-injection, owasp, database

## Overview
SQL injection is a code injection technique where malicious SQL statements are inserted into application queries. It's consistently ranked in the OWASP Top 10.

## CWE Classification
- CWE-89: Improper Neutralization of Special Elements used in an SQL Command ('SQL Injection')

## Common Vulnerabilities

### String Concatenation (CRITICAL)
Never concatenate user input directly into SQL queries:

```csharp
// ❌ VULNERABLE
string query = "SELECT * FROM Users WHERE Username = '" + username + "'";
```

This allows attackers to inject SQL:
- Input: `admin' OR '1'='1`
- Result: `SELECT * FROM Users WHERE Username = 'admin' OR '1'='1'`

### Dynamic Query Building (HIGH RISK)
Building queries with string formatting is equally dangerous:

```csharp
// ❌ VULNERABLE
string query = string.Format("SELECT * FROM Products WHERE Id = {0}", productId);
```

## Secure Solutions

### 1. Parameterized Queries (RECOMMENDED)
Always use parameterized queries with ADO.NET:

```csharp
// ✅ SECURE
using (var command = new SqlCommand("SELECT * FROM Users WHERE Username = @username", connection))
{
    command.Parameters.AddWithValue("@username", username);
    var result = command.ExecuteReader();
}
```

### 2. Entity Framework (RECOMMENDED)
EF Core properly parameterizes queries by default:

```csharp
// ✅ SECURE
var user = await context.Users
    .Where(u => u.Username == username)
    .FirstOrDefaultAsync();
```

### 3. Stored Procedures (ACCEPTABLE)
Stored procedures with parameters provide protection:

```csharp
// ✅ SECURE
using (var command = new SqlCommand("GetUserByUsername", connection))
{
    command.CommandType = CommandType.StoredProcedure;
    command.Parameters.AddWithValue("@username", username);
    var result = command.ExecuteReader();
}
```

## Warning Signs in Code Review

Look for these patterns:
- String concatenation with `+` operator in SQL contexts
- `string.Format()` or `$""` interpolation in queries
- Dynamic SQL construction from user input
- Missing `@` parameter prefixes
- Direct use of `Request.Query[]` or `Request.Form[]` in queries

## Additional Considerations

### Input Validation
While not a complete solution, validate input types:
- Use whitelist validation for expected patterns
- Reject unexpected characters
- Limit input length

### Principle of Least Privilege
Database accounts should have minimal permissions:
- Read-only where possible
- No admin or schema modification rights
- Specific table/view access only

## References
- OWASP Top 10 A03:2021 - Injection
- CWE-89
- Microsoft Security Guidelines: https://docs.microsoft.com/en-us/sql/relational-databases/security/sql-injection