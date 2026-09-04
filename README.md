# 🌙 Lunar Pijamas

E-commerce fullstack para loja de pijamas, desenvolvido como Projeto Integrado Multidisciplinar (PIM) do curso de Tecnologia em Análise e Desenvolvimento de Sistemas.

> Projeto acadêmico em equipe, com foco em back-end .NET, persistência de dados e experiência de compra completa (catálogo → carrinho → checkout).

## 📋 Sobre o projeto

O Lunar Pijamas é uma aplicação web de vendas on-line que cobre o fluxo completo de um e-commerce: cadastro e login de clientes, navegação e filtro de produtos, carrinho de compras, checkout com validação de estoque e um dashboard administrativo com indicadores de vendas.

## ✨ Funcionalidades

- **Autenticação de clientes** — cadastro, login, controle de sessão e logout
- **Catálogo de produtos** — listagem com busca e filtros por categoria, tamanho, cor e preço máximo
- **Carrinho de compras** — adição, remoção e cálculo automático do total, persistido em sessão
- **Checkout** — validação de estoque no fechamento do pedido e registro da venda
- **Dashboard administrativo** — faturamento total, quantidade de produtos, alertas de estoque baixo e ranking de produtos mais vendidos
- **Cadastro de produtos (admin)** — criação de novos itens no catálogo

## 🛠️ Tecnologias utilizadas

**Back-end**
- C# / .NET 8
- ASP.NET Core MVC
- Entity Framework Core
- SQLite

**Front-end**
- HTML5, CSS3, JavaScript
- Bootstrap

**Ferramentas**
- Git / GitHub
- Visual Studio

## 🗂️ Estrutura do projeto

```
LunarPijamas/
├── Controllers/     # Home, Produtos, Carrinho, Clientes, Dashboard
├── Models/          # Produto, Cliente, Venda, ItemVenda
├── Data/            # DbContext e SeedData (dados iniciais)
├── Views/           # Páginas MVC (Razor)
└── wwwroot/         # CSS, JS e bibliotecas estáticas
```

## 🚀 Como rodar o projeto localmente

Pré-requisitos: [.NET 8 SDK](https://dotnet.microsoft.com/download) instalado.

```bash
# Clone o repositório
git clone https://github.com/seu-usuario/lunar-pijamas.git
cd lunar-pijamas

# Restaure as dependências
dotnet restore

# Aplique as migrations (cria o banco SQLite)
dotnet ef database update

# Rode a aplicação
dotnet run
```

Depois é só acessar `https://localhost:xxxx` no navegador (a porta é exibida no terminal ao rodar).

## 📌 Status

Projeto acadêmico desenvolvido em [JUNHO/2026] durante o curso de ADS na UNIP.

## 👤 Autor

**Lucas Jonatas dos Santos Silva**
Estudante de ADS | Desenvolvedor Fullstack .NET
[LinkedIn](https://linkedin.com/in/lucas-santos-76a3a7343)
