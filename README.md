# EduControl Server

Backend do EduControl desenvolvido em ASP.NET Core 10 e PostgreSQL. A estrutura segue o projeto de referência `Estoque.Server`, separando endpoints, serviços, repositórios, modelos e validações.

## Requisitos

- .NET SDK 10
- PostgreSQL 13 ou superior, ou Docker Desktop

## Início rápido

1. Inicie o PostgreSQL:

   ```powershell
   docker compose up -d
   ```

2. Inicie a API:

   ```powershell
   dotnet run
   ```

3. Acesse o documento OpenAPI em `http://localhost:5081/openapi/v1.json`.

A API cria as tabelas e os dados demonstrativos automaticamente na primeira execução.

Como alternativa, abra `database.sql` no DBeaver. Execute somente a primeira linha conectado ao banco `postgres`; ela cria `educontrol_db`. Depois, conecte-se a `educontrol_db` e execute o restante do arquivo a partir de `BEGIN`.

## Configuração

A conexão padrão está em `appsettings.json`:

```text
Host=localhost;Port=5432;Database=educontrol_db;Username=postgres;Password=postgres
```

A senha local fica somente em `appsettings.Development.json`. Em outros ambientes, configure a conexão com variável de ambiente:

```powershell
$env:ConnectionStrings__DefaultConnection="Host=...;Database=...;Username=...;Password=..."
```

## Contas iniciais

| Perfil | E-mail | Senha |
|---|---|---|
| Direção | `diretora@email.com.br` | `12345678` |
| Professora | `professora@email.com.br` | `12345678` |

Troque essas senhas antes de disponibilizar o sistema em qualquer ambiente compartilhado.

## Frontend

Crie um arquivo `.env.local` no projeto `educacontrol`:

```env
VITE_AUTH_MODE=api
VITE_AUTH_API_URL=http://localhost:5081
```

No modo `api`, o frontend utiliza os endpoints de autenticação, perfil, turmas, alunos, atividades, notas, recuperações e notificações.

## Endpoints principais

- `POST /api/auth/login`
- `GET /api/auth/session`
- `POST /api/auth/logout`
- `PUT /api/auth/profile`
- `/api/users`
- `/api/classes`
- `/api/students`
- `/api/activities`
- `/api/grade-entries`
- `/api/recoveries`
- `/api/notifications`
- `GET /health`

## Segurança e regras

- Senhas armazenadas com `PasswordHasher` do ASP.NET Core.
- Sessão em cookie `HttpOnly`.
- Limitação de tentativas no login.
- CORS restrito às origens configuradas.
- Direção administra usuários, turmas e alunos e revisa atividades e notas.
- Professores acessam somente suas turmas, criam atividades e lançam notas.
- Transições de aprovação são validadas no servidor.
- Exclusões que deixariam registros órfãos são bloqueadas.
- Ações relevantes são registradas na tabela de auditoria.
- Professores somente alteram atividades e lançamentos criados por eles.
- Notificações de revisão são enviadas ao professor responsável.

## Testes

```powershell
dotnet test EduControl.slnx
```

## Estrutura

```text
Controllers/   Endpoints HTTP
Data/          Inicialização e seed do PostgreSQL
Models/        Entidades, enums e contratos
Repositories/  Consultas SQL parametrizadas
Services/      Regras de negócio e autorização
Validations/   Erros e middleware de exceções
database.sql   Esquema completo e dados demonstrativos
EduControl.Server.Tests/ Testes automatizados
```
