using Microsoft.EntityFrameworkCore;

namespace Persistence.Context;

/// <summary>Banco do servidor de autenticação. As tabelas de usuários entram na etapa 2.</summary>
public class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options);
