using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. CONFIGURAÇÃO DA INFRAESTRUTURA (VARIÁVEIS DE AMBIENTE)
// ==========================================
// Em produção, o servidor vai ler a variável "DATABASE_URL" de forma segura.
string connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
                          ?? "Host=localhost;Database=AttendanceDb;Username=postgres;Password=local_secret";

builder.Services.AddSingleton<IDatabaseSettings>(new DatabaseSettings(connectionString));
builder.Services.AddScoped<IClassLogRepository, MockClassLogRepository>();

var app = builder.Build();
app.UseHttpsRedirection();

// ==========================================
// 2. CAMADA DE APLICAÇÃO (ENDPOINTS / CASOS DE USO)
// ==========================================

// Endpoint para registrar a chamada do dia
app.MapPost("/api/class-logs", async ([FromBody] RegisterRollCallRequest request, IClassLogRepository repository) =>
{
    try
    {
        // 1. Cria a raiz do agregado (Domínio)
        var classLog = new ClassLog(request.CourseId, request.ClassDate);

        // 2. Executa a regra de negócio do domínio (Linguagem Ubíqua)
        classLog.RegisterRollCall(request.AttendanceList);

        // 3. Persiste o estado através da infraestrutura
        await repository.SaveAsync(classLog);

        return Results.Created($"/api/class-logs/{classLog.Id}", new { classLog.Id, Status = "Chamada registrada com sucesso!" });
    }
    catch (BusinessException ex)
    {
        // Captura erros de regras de negócio violadas
        return Results.BadRequest(new { Erro = ex.Message });
    }
});

// Endpoint para justificar uma falta (Caso de uso específico)
app.MapPost("/api/class-logs/{id:guid}/justify", async (Guid id, [FromBody] JustifyAbsenceRequest request, IClassLogRepository repository) =>
{
    try
    {
        var classLog = await repository.GetByIdAsync(id);
        if (classLog == null) return Results.NotFound("Diário de classe não encontrado.");

        // Executa a regra de negócio no domínio (Valida os 5 dias, etc)
        classLog.ExcuseAbsence(request.StudentId, request.Reason);

        await repository.SaveAsync(classLog);
        return Results.Ok(new { Status = "Falta justificada com sucesso." });
    }
    catch (BusinessException ex)
    {
        return Results.BadRequest(new { Erro = ex.Message });
    }
});

app.Run();

// ==========================================
// 3. CAMADA DE DOMÍNIO (O CORAÇÃO DO SISTEMA)
// ==========================================

public enum AttendanceStatus { Present, Absent, Excused }

// Exceção customizada para isolar erros de negócio de erros de infraestrutura
public class BusinessException : Exception 
{ 
    public BusinessException(string message) : base(message) {} 
}

// Entidade Interna do Agregado
public class AttendanceRecord
{
    public Guid StudentId { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public string? Reason { get; private set; }

    public AttendanceRecord(Guid studentId, AttendanceStatus status, string? reason = null)
    {
        StudentId = studentId;
        Status = status;
        Reason = reason;
    }

    public void Justify(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessException("É necessário informar o motivo da justificativa.");
        
        Status = AttendanceStatus.Excused;
        Reason = reason;
    }
}

// Raiz do Agregado (Aggregate Root)
public class ClassLog
{
    public Guid Id { get; private set; }
    public Guid CourseId { get; private set; }
    public DateTime ClassDate { get; private set; }
    public bool IsClosed { get; private set; }
    
    private readonly List<AttendanceRecord> _records = new();
    public IReadOnlyCollection<AttendanceRecord> Records => _records.AsReadOnly();

    public ClassLog(Guid courseId, DateTime classDate)
    {
        if (classDate > DateTime.Today)
            throw new BusinessException("Não é possível abrir um diário de classe para uma data futura.");

        Id = Guid.NewGuid();
        CourseId = courseId;
        ClassDate = classDate;
        IsClosed = false;
    }

    public void RegisterRollCall(Dictionary<Guid, AttendanceStatus> attendanceList)
    {
        if (IsClosed) 
            throw new BusinessException("Este diário de classe já foi fechado e não aceita modificações.");

        if (attendanceList == null || !attendanceList.Any())
            throw new BusinessException("A lista de chamada não pode estar vazia.");

        _records.Clear();
        foreach (var item in attendanceList)
        {
            _records.Add(new AttendanceRecord(item.Key, item.Value));
        }
    }

    public void ExcuseAbsence(Guid studentId, string reason)
    {
        // Regra de Negócio restrita: Máximo 5 dias para aceitar justificativa
        if ((DateTime.Today - ClassDate).TotalDays > 5)
            throw new BusinessException("O prazo de 5 dias para justificar faltas deste diário já expirou.");

        var record = _records.FirstOrDefault(r => r.StudentId == studentId);
        if (record == null)
            throw new BusinessException("Este aluno não faz parte desta lista de chamada.");

        record.Justify(reason);
    }
}

// Interfaces de abstração
public interface IClassLogRepository
{
    Task SaveAsync(ClassLog classLog);
    Task<ClassLog?> GetByIdAsync(Guid id);
}

public interface IDatabaseSettings { string ConnectionString { get; } }

// ==========================================
// 4. DETALHES DE INFRAESTRUTURA & DTOs
// ==========================================

public class DatabaseSettings : IDatabaseSettings
{
    public string ConnectionString { get; }
    public DatabaseSettings(string connectionString) => ConnectionString = connectionString;
}

// Repositório simulado em memória usando a ConnectionString injetada
public class MockClassLogRepository : IClassLogRepository
{
    private static readonly List<ClassLog> _databaseMock = new();
    private readonly string _connectionString;

    public MockClassLogRepository(IDatabaseSettings settings)
    {
        _connectionString = settings.ConnectionString;
    }

    public Task SaveAsync(ClassLog classLog)
    {
        // Aqui você usaria a _connectionString real com Dapper ou Entity Framework
        // Console.WriteLine($"Persistindo dados usando a string segura: {_connectionString}");
        
        var existing = _databaseMock.FirstOrDefault(x => x.Id == classLog.Id);
        if (existing != null) _databaseMock.Remove(existing);
        
        _databaseMock.Add(classLog);
        return Task.CompletedTask;
    }

    public Task<ClassLog?> GetByIdAsync(Guid id)
    {
        var result = _databaseMock.FirstOrDefault(x => x.Id == id);
        return Task.FromResult(result);
    }
}

// Objetos de transferência de dados (Contratos da API)
public record RegisterRollCallRequest(Guid CourseId, DateTime ClassDate, Dictionary<Guid, AttendanceStatus> AttendanceList);
public record JustifyAbsenceRequest(Guid StudentId, string Reason);