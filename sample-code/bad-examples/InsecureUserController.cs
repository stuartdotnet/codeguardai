namespace SampleApp.Controllers;

// This file contains INTENTIONAL security vulnerabilities and code quality issues
// for demonstration purposes in the CodeGuard AI review system

public class InsecureUserController : Controller
{
    private string connectionString = "Server=localhost;Database=MyApp;User Id=sa;Password=admin123;";
    
    // VULNERABILITY: SQL Injection via string concatenation
    // QUALITY: Method doing too much (SRP violation)
    // QUALITY: No async/await
    [HttpGet]
    public IActionResult GetUser(string username, string password)
    {
        SqlConnection conn = new SqlConnection(connectionString);
        conn.Open();
        
        // CRITICAL: SQL Injection vulnerability
        string query = "SELECT * FROM Users WHERE Username = '" + username + 
                      "' AND Password = '" + password + "'";
        
        SqlCommand cmd = new SqlCommand(query, conn);
        var reader = cmd.ExecuteReader();
        
        if (reader.Read())
        {
            // SECURITY: Exposing sensitive data
            var user = new
            {
                Id = reader["Id"],
                Username = reader["Username"],
                Password = reader["Password"], // Exposing password!
                SSN = reader["SSN"], // Exposing SSN!
                CreditCard = reader["CreditCard"]
            };
            
            return Json(user);
        }
        
        // QUALITY: Not disposing resources properly
        return NotFound();
    }
    
    // VULNERABILITY: Mass assignment vulnerability
    // QUALITY: No input validation
    [HttpPost]
    public IActionResult CreateUser(string username, string password, bool isAdmin)
    {
        // SECURITY: Storing plain text password
        // SECURITY: No authorization check for isAdmin
        string query = $"INSERT INTO Users (Username, Password, IsAdmin) VALUES ('{username}', '{password}', '{isAdmin}')";
        
        SqlConnection conn = new SqlConnection(connectionString);
        conn.Open();
        SqlCommand cmd = new SqlCommand(query, conn);
        cmd.ExecuteNonQuery();
        
        return Ok("User created");
    }
    
    // VULNERABILITY: Authentication bypass
    // QUALITY: Boolean trap pattern
    public bool ValidateUser(string user, string pass, bool rememberMe, bool checkExpiry, bool validateRole)
    {
        // QUALITY: Multiple boolean parameters (Boolean Trap anti-pattern)
        // SECURITY: Weak authentication logic
        if (user.Length > 0 && pass.Length > 0)
        {
            return true; // Always returns true if not empty!
        }
        
        return false;
    }
    
    // QUALITY: Method with too many responsibilities
    // QUALITY: No error handling
    // QUALITY: Deeply nested conditionals
    public void ProcessUserData(int userId)
    {
        var conn = new SqlConnection(connectionString);
        conn.Open();
        
        var cmd = new SqlCommand("SELECT * FROM Users WHERE Id = " + userId, conn);
        var reader = cmd.ExecuteReader();
        
        if (reader.Read())
        {
            if (reader["IsActive"].ToString() == "true")
            {
                if (reader["EmailVerified"].ToString() == "true")
                {
                    if (reader["AccountType"].ToString() == "Premium")
                    {
                        // QUALITY: Magic strings
                        // QUALITY: Deep nesting (arrow anti-pattern)
                        SendPremiumWelcomeEmail(reader["Email"].ToString());
                        UpdateLastLogin(userId);
                        LogActivity(userId, "login");
                        GenerateReport(userId);
                    }
                }
            }
        }
    }
    
    // QUALITY: Poor naming
    // QUALITY: No parameters validation
    private void SendPremiumWelcomeEmail(string e) { }
    private void UpdateLastLogin(int id) { }
    private void LogActivity(int id, string a) { }
    private void GenerateReport(int id) { }
}