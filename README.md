# 🎓 Sistema de Presença Escolar (DDD Architecture)

Este é um projeto prático de **Controle de Frequência e Presença** construído com C# e .NET. O objetivo principal deste repositório é demonstrar a aplicação de **Domain-Driven Design (DDD)**, isolamento de regras de negócio, e boas práticas de deploy e segurança (Twelve-Factor App).

## 🚀 Tecnologias Utilizadas

* **Linguagem:** C# / .NET (Web API)
* **Arquitetura:** Domain-Driven Design (DDD), Clean Architecture Concepts
* **Banco de Dados:** PostgreSQL (via [Neon.tech](https://neon.tech/))
* **Hospedagem/Deploy:** [Render](https://render.com/)

---

## 🧠 Modelagem de Domínio e Regras de Negócio

Diferente de sistemas com "modelo anêmico" (CRUD simples), este projeto foca em um **Domínio Rico**. O agregado principal é o `ClassLog` (Diário de Classe), que protege as seguintes invariantes (regras rígidas):

1. **Bloqueio Temporal:** Não é possível abrir um Diário de Classe para datas futuras.
2. **Prazo de Justificativa:** O sistema rejeita atestados/justificativas de falta submetidas após o prazo de 5 dias corridos da data da aula.
3. **Encapsulamento:** Nenhuma classe externa consegue alterar o status de presença de um aluno sem passar pelos métodos e validações oficiais do domínio.

### 🗣️ Linguagem Ubíqua

| Termo (Negócio & Código) | Definição |
| :--- | :--- |
| **ClassLog** (Diário de Classe) | O registro oficial de uma aula específica onde as presenças são computadas. |
| **RollCall** (Chamada) | O ato de verificar quem está presente ou ausente. |
| **AttendanceRecord** | O status individual de um aluno em uma aula específica. |
| **ExcuseAbsence** | Ação de justificar uma falta mediante validação de prazos. |

---

## ⚙️ Como executar o projeto localmente

### 1. Pré-requisitos
* SDK do [.NET 8 ou superior](https://dotnet.microsoft.com/download)
* Acesso a um banco de dados PostgreSQL (pode ser local ou nuvem)

### 2. Configurando Variáveis de Ambiente
O sistema protege informações sensíveis lendo-as diretamente das variáveis de ambiente do sistema operacional, sem arquivos `.json` ou `.env` expostos.

No seu terminal, defina a string de conexão:

**No Windows (PowerShell):**
```powershell
$env:DATABASE_URL="Host=localhost;Database=PresenceDb;Username=postgres;Password=sua_senha"

```
**No Linux/Mac:**
```bash
export DATABASE_URL="Host=localhost;Database=PresenceDb;Username=postgres;Password=sua_senha"

```
### 3. Rodando a Aplicação
Navegue até a pasta da API e execute:
```bash
dotnet run

```
A API estará disponível em http://localhost:5000 ou https://localhost:5001.
## 📡 Endpoints da API
Abaixo estão os principais endpoints para interagir com o sistema.
### Registrar Chamada Diária
Cria um Diário de Classe e computa a presença dos alunos.
 * **POST** /api/class-logs
 * **Body:**
```json
{
  "courseId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "classDate": "2026-05-18T00:00:00Z",
  "attendanceList": {
    "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d": 0,
    "1c9d6f3a-4b8c-4d2e-8f1a-9b3c4d5e6f7a": 1
  }
}

```
*(Nota: Valores do status -> 0: Present, 1: Absent, 2: Excused)*
### Justificar Falta
Altera o status de uma falta se estiver dentro do prazo regulamentar.
 * **POST** /api/class-logs/{id_do_diario}/justify
 * **Body:**
```json
{
  "studentId": "1c9d6f3a-4b8c-4d2e-8f1a-9b3c4d5e6f7a",
  "reason": "Atestado médico anexado."
}

```
## ☁️ Deploy em Produção
Este sistema foi preparado para Continuous Deployment. Sempre que um *push* é feito na branch main, o código é enviado para o repositório e integrado com o **Render**, que compila a aplicação C# e a publica de forma automatizada, lendo a variável DATABASE_URL diretamente do painel da nuvem.
*Projeto desenvolvido para fins de portfólio e demonstração de arquitetura de software.*
```
