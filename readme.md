# 🛡️ CodeGuard AI - Multi-Agent Code Review System

An intelligent code review system powered by Azure OpenAI that uses multiple specialized AI agents to perform comprehensive security and quality analysis of C# codebases.

## 🌟 Features

- **Multi-Agent Architecture**: Specialized agents for different review concerns
  - **Quality Agent**: Reviews code structure, design patterns, SOLID principles, testability
  - **Security Agent**: Identifies vulnerabilities, OWASP Top 10, CWE classifications

- **RAG (Retrieval-Augmented Generation)**: Agents query a knowledge base of best practices to ground their reviews in established guidelines

- **MCP Integration**: Uses Model Context Protocol (filesystem) to read code files

- **Detailed Reporting**: Generates comprehensive reports with severity levels, code snippets, and actionable recommendations

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────┐
│                  Program.cs                         │
│              (Console Application)                  │
└────────────────────┬────────────────────────────────┘
                     │
                     ▼
┌─────────────────────────────────────────────────────┐
│             ReviewOrchestrator                      │
│          (Coordinates agent reviews)                │
└─────┬────────────────────────────────────────┬──────┘
      │                                        │
      ▼                                        ▼
┌──────────────────┐                 ┌──────────────────┐
│  Quality Agent   │                 │  Security Agent  │
│                  │                 │                  │
│ • SOLID          │                 │ • SQL Injection  │
│ • Code Smells    │                 │ • XSS            │
│ • Design Patterns│                 │ • Auth Issues    │
└────────┬─────────┘                 └────────┬─────────┘
         │                                    │
         │         ┌──────────────────┐       │
         └────────▶│ Knowledge Base   │◀──────┘
                   │   RAG Service    │
                   │                  │
                   │ • Security docs  │
                   │ • Quality guides │
                   │ • Best practices │
                   └────────┬─────────┘
                            │
                   ┌────────▼──────────┐
                   │  Azure OpenAI     │
                   │ • GPT-4           │
                   │ • Embeddings      │
                   └───────────────────┘
```

## 🚀 Getting Started

### Prerequisites

- .NET 8.0 SDK
- Azure OpenAI Service (with GPT-4 and text-embedding-ada-002 deployments)
- Visual Studio 2022 or VS Code

### Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/CodeGuardAI.git
   cd CodeGuardAI
   ```

2. **Configure Azure OpenAI**
   
   Create `appsettings.local.json` in the `src/CodeGuardAI.Console` directory:
   
   ```json
   {
     "AzureOpenAI": {
       "Endpoint": "https://your-resource.openai.azure.com/",
       "ApiKey": "your-api-key-here",
       "ChatDeploymentName": "gpt-4",
       "EmbeddingDeploymentName": "text-embedding-ada-002"
     }
   }
   ```

**Configure Secrets**

1. Initialize user secrets:
```bash
   cd src/CodeGuardAI.Console
   dotnet user-secrets init
```

2. Set your Azure OpenAI credentials:
```bash
   dotnet user-secrets set "AzureOpenAI:Endpoint" "https://your-resource.openai.azure.com/"
   dotnet user-secrets set "AzureOpenAI:ApiKey" "your-api-key-here"
```

3. Update deployment names in `appsettings.json` if needed.

3. **Build the solution**
   ```bash
   dotnet build
   ```

4. **Run the application**
   ```bash
   cd src/CodeGuardAI.Console
   dotnet run
   ```

   Or specify a directory:
   ```bash
   dotnet run -- /path/to/your/code
   ```

## 📁 Project Structure

```
CodeGuardAI/
├── src/
│   ├── CodeGuardAI.Core/          # Domain models and interfaces
│   ├── CodeGuardAI.Agents/        # Agent implementations
│   ├── CodeGuardAI.Infrastructure/# Azure services, MCP, RAG
│   └── CodeGuardAI.Console/       # CLI application
├── knowledge-base/                # Best practices documentation
│   ├── security/
│   └── quality/
├── sample-code/                   # Example code for testing
│   ├── good-examples/
│   └── bad-examples/
└── tests/                         # Unit and integration tests
```

## 🧠 Knowledge Base

The system includes a curated knowledge base of:

- **Security Guidelines**
  - SQL Injection prevention
  - OWASP Top 10
  - .NET security patterns
  
- **Quality Standards**
  - SOLID principles
  - Clean code practices
  - Design patterns
  
- **Testing Best Practices**
  - TDD patterns
  - Unit testing guidelines

You can extend the knowledge base by adding markdown files to the `knowledge-base/` directory.

## 📊 Sample Output

```
╔══════════════════════════════════════════════════════════════╗
║                     CodeGuard AI                             ║
║            Multi-Agent Code Review System                    ║
╚══════════════════════════════════════════════════════════════╝

🔄 Initializing knowledge base...
✅ Knowledge base initialized

🔍 Reviewing directory: ./sample-code/bad-examples
⏳ This may take a few moments...

═════════════════════════════════════════════════════════════
                        REVIEW RESULTS
═════════════════════════════════════════════════════════════

🔴 InsecureUserController.cs
   Issues: 12 (5 critical)
   Duration: 3.45s
   Quality: 6, Security: 6
   Top Issues:
      🔴 Line 23: SQL Injection via String Concatenation
      🔴 Line 51: Plain Text Password Storage
      🔴 Line 30: Sensitive Data Exposure

═════════════════════════════════════════════════════════════
SUMMARY
═════════════════════════════════════════════════════════════
Files Reviewed:    1
Total Issues:      12
Critical Issues:   5
Quality Issues:    6
Security Issues:   6
═════════════════════════════════════════════════════════════
```

## 🔍 How It Works

1. **Initialization**: The system loads and indexes the knowledge base using Azure OpenAI embeddings

2. **File Reading**: MCP filesystem service reads C# files from the target directory

3. **Agent Review**: Each agent:
   - Queries the knowledge base for relevant guidelines (RAG)
   - Sends code + context to Azure OpenAI
   - Receives structured findings in JSON format
   - Cites knowledge base references

4. **Orchestration**: The orchestrator runs agents in parallel and consolidates results

5. **Reporting**: Generates console output and optional markdown reports

## 🎯 Use Cases

- **Pre-commit Reviews**: Run locally before committing code
- **CI/CD Integration**: Add to build pipelines for automated reviews
- **Technical Debt Analysis**: Identify areas needing refactoring
- **Security Audits**: Find vulnerabilities before production
- **Learning Tool**: Understand best practices through AI explanations

## 🛠️ Technologies

- **.NET 8.0**: Modern C# with latest features
- **Azure OpenAI**: GPT-4 for analysis, Ada-002 for embeddings
- **Model Context Protocol (MCP)**: Filesystem access
- **Semantic Kernel** (future): For advanced orchestration
- **Dependency Injection**: Clean architecture with testability

## 🧪 Testing

Run unit tests:
```bash
dotnet test
```

Test with sample bad code:
```bash
dotnet run -- ./sample-code/bad-examples
```

## 📈 Future Enhancements

- [ ] GitHub MCP integration for PR reviews
- [ ] Azure DevOps integration
- [ ] Support for more languages (JavaScript, TypeScript, Python)
- [ ] Custom rule engine for organization-specific standards
- [ ] Azure AI Search for production-scale knowledge base
- [ ] Web UI for reports
- [ ] Historical trend analysis
- [ ] Team dashboards

## 🤝 Contributing

Contributions welcome! Please:
1. Fork the repository
2. Create a feature branch
3. Write tests for new functionality
4. Submit a pull request

## 📄 License

MIT License - see LICENSE file for details

## 👤 Author

**Stuart Dobson**
- LinkedIn: [linkedin.com/in/stuartdonet](https://linkedin.com/in/stuartdonet)
- Website: [stuartdobson.net](https://stuartdobson.net)
- GitHub: [github.com/stuartdotnet](https://github.com/stuartdotnet)

## 🙏 Acknowledgments

- Azure OpenAI for powering the AI agents
- Anthropic's MCP for file system integration
- OWASP for security guidelines
- Uncle Bob Martin for SOLID principles

---