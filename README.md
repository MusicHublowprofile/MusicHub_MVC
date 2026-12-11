# MusicHub

O MusicHub nasceu da ideia de reunir músicas, artistas e álbuns em um só lugar, para que encontrar a próxima faixa seja tão simples quanto dar o play.

É uma aplicação web feita em **ASP.NET Core MVC** com **SQL Server**. Quem é cliente explora o catálogo e curte as músicas de que mais gosta. Quem é administrador cuida de todo o conteúdo e dos usuários da plataforma.

## O que dá para fazer

**Qualquer visitante pode:**
- Criar uma conta com nome de usuário, e-mail e senha. Entrar com e-mail e senha.
- Navegar pelo catálogo de artistas e abrir a página de cada um para ver suas músicas.

**Quem é cliente também pode:**
- Ver a página inicial com artistas em destaque, álbuns e músicas recentes, e buscar por qualquer um deles.
- Curtir e descurtir músicas, e acompanhar tudo na página de curtidas.
- Editar o próprio perfil: nome de usuário, e-mail, senha, celular, data de nascimento e foto.

**Quem é administrador também pode:**
- Cadastrar, editar e excluir artistas, álbuns e músicas (com capas e gêneros).
- Gerenciar os gêneros musicais.
- Gerenciar os usuários da plataforma.
- Para criar uma conta de administrador é preciso informar um código secreto, definido por quem hospeda o sistema.

## Tecnologias

- **ASP.NET Core MVC** (.NET 10)
- **SQL Server** com **Entity Framework Core 10** (abordagem database-first)
- **Autenticação por cookies**, com senhas protegidas pelo `PasswordHasher` do ASP.NET Core Identity
- **SkiaSharp** para tratar as imagens enviadas
- **DotNetEnv** para ler as configurações de um arquivo `.env`
- **Razor Views**, CSS e JavaScript puro no front-end, com a fonte Poppins

## Antes de começar

Você vai precisar de:

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Um SQL Server acessível (local, Express, Docker ou remoto)
- Git

## Como rodar

1. Clone o repositório:

   ```bash
   git clone https://github.com/MusicHublowprofile/MusicHub_MVC.git
   cd MusicHub_MVC
   ```

2. Crie o seu arquivo `.env` a partir do modelo:

   ```bash
   cp .env.example .env
   ```

3. Abra o `.env` e preencha com os dados do seu banco (a próxima seção explica como).

4. Confira se o banco já existe com as tabelas descritas em [Banco de dados](#banco-de-dados).

5. Restaure os pacotes e rode o projeto:

   ```bash
   dotnet restore
   dotnet run
   ```

6. Abra no navegador:
   - http://localhost:5260
   - ou https://localhost:7173, se rodar com `dotnet run --launch-profile https`

## Configuração

As variáveis ficam no arquivo `.env`, que não vai para o Git.

| Variável | Para que serve |
| --- | --- |
| `ConnectionStrings__ConexaoPadrao` | String de conexão com o SQL Server. É obrigatória. |
| `MUSICHUB_ADMIN_CODE` | Código pedido no cadastro de administrador. Se ficar em branco, ninguém consegue criar uma conta de administrador. |

Um exemplo de `.env`:

```env
# Se você usa a autenticação do Windows:
ConnectionStrings__ConexaoPadrao="Server=SEU_SERVIDOR;Database=SEU_DATABASE;Trusted_Connection=True;TrustServerCertificate=True"

# Se você usa usuário e senha do SQL Server, troque a linha de cima por esta:
# ConnectionStrings__ConexaoPadrao="Server=SEU_SERVIDOR;Database=SEU_DATABASE;User Id=SEU_USUARIO;Password=SUA_SENHA;TrustServerCertificate=True"

MUSICHUB_ADMIN_CODE="escolha-um-codigo-forte"
```

> Cuidado para nunca commitar o `.env`, porque ele guarda senhas e códigos secretos.

## Usando o sistema

1. Ao abrir o site, você cai na tela de **cadastro**.
2. Crie uma conta de **cliente**. Para ser **administrador**, marque essa opção e informe o código definido em `MUSICHUB_ADMIN_CODE`.
3. Faça login com seu e-mail e senha.
4. Como cliente, é só explorar: buscar músicas e artistas, curtir faixas e ajustar seu perfil.
5. Como administrador, o menu leva você direto para o cadastro de artistas, álbuns, músicas e gêneros, e para a gestão de usuários.

## Banco de dados

Aqui usamos a abordagem **database-first**: o `AppDbContext` conversa com um banco que já existe, e não há migrations. As entidades mapeadas são:

- `Usuario`, que se divide em `Cliente` e `Administrador` (cada usuário é um ou outro)
- `Artista`, `Album` e `Musica`
- `Genero` e `Musica_Genero`, que liga músicas a gêneros
- `Favorito`, com as curtidas dos clientes (uma por cliente e música)
- `Playlist` e `Playlist_Musica`, que já existem no banco, mas ainda não têm telas

O CRUD de músicas recalcula a quantidade e a duração dos álbuns na mesma transação da música. Publique essa versão antes de remover o gatilho antigo de álbuns. Depois de importar faixas ou vínculos manualmente pelo SSMS, execute na pasta do projeto:

```powershell
dotnet run -- --recalcular-totais
```

O comando usa a conexão do .env, calcula os totais no C# e encerra. Execute depois de salvar a carga manual no banco.

O mapeamento de playlists usa `Playlist.IdUsuario`, que referencia `Usuario`. O gatilho de playlists nos bancos existentes deve permanecer até que o módulo seja integrado com a atualização da quantidade no C# e os testes de autorização sejam concluídos.

## Como o projeto está organizado

```
MusicHub_MVC/
├── Controllers/       # Recebem as requisições (Login, Home, Musicas, Album, Artista, Usuario, Perfil, Curtidas)
├── Models/            # Entidades do banco
├── ViewModels/        # Dados que trafegam entre as telas e os controllers
├── Views/             # Páginas Razor (.cshtml) e layouts compartilhados
├── Data/              # AppDbContext (Entity Framework Core)
├── Infraestrutura/    # Apoio ao tratamento das imagens do catálogo
├── Properties/        # launchSettings.json, com portas e perfis de execução
├── wwwroot/           # Arquivos estáticos: css, js, imagens e fontes
├── Program.cs         # Configuração geral: autenticação, limite de requisições etc.
└── .env.example       # Modelo das variáveis de ambiente
```

## Segurança

Alguns cuidados que tomamos no projeto:

- As senhas são guardadas com hash, nunca em texto puro.
- O login usa cookie `HttpOnly` que expira em 8 horas, e o sistema confere no banco se o usuário continua válido a cada requisição.
- Cada tela respeita o perfil de quem está logado (cliente ou administrador).
- Os formulários têm proteção contra CSRF.
- Login e cadastro aceitam no máximo 10 tentativas por minuto por IP.
- Imagens enviadas têm até 5 MB e só são aceitas se o conteúdo for realmente JPG, PNG ou WebP.
- O código de administrador é comparado de forma segura contra ataques de tempo.

## Equipe

Este projeto foi feito por:

- Gustavo Rodrigues
- Augusto Vicente
- Felipe de Oliveira
- Matheus Andrade
- Pedro Stain
- Leandro Delavale

## Licença

Ainda não definimos a licença do projeto.
