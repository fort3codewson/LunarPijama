using Microsoft.EntityFrameworkCore;
using LunarPijamas.Models;
using System.Collections.Generic;

namespace LunarPijamas.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new LunarDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<LunarDbContext>>()))
            {
                context.Database.EnsureCreated();

                // Admin padrão
                if (!context.Admins.Any())
                {
                    context.Admins.Add(new Admin { Email = "admin@lunar.com", Senha = "admin123" });
                    context.SaveChanges();
                }

                var produtosParaRemover = context.Produtos
                    .Where(p => p.Nome == "Pijama VS Love" || p.Nome == "Pijama Nuvem")
                    .ToList();

                if (produtosParaRemover.Any())
                {
                    context.Produtos.RemoveRange(produtosParaRemover);
                }

                var seedProdutos = new List<Produto>
                {
                    new Produto { Nome = "Pijama Rosa Chiclete", Descricao = "Pijama em rosa vibrante, leve e confortável para noites descontraídas.", Preco = 89.90m, Estoque = 20, Categoria = "Feminino", Tamanho = "GG", Cor = "Rosa", ImagemUrl = "/images/pijama1.jpg" },
                    new Produto { Nome = "Pijama Azul Celestial", Descricao = "Conjunto azul em tecido macio, com caimento leve e acabamento elegante.", Preco = 109.90m, Estoque = 12, Categoria = "Unissex", Tamanho = "G", Cor = "Azul Marinho", ImagemUrl = "/images/pijama2.jpg" },
                    new Produto { Nome = "Pijama Hello Kitty", Descricao = "Pijama confortável com estampa da Hello Kitty, perfeito para noites aconchegantes.", Preco = 99.90m, Estoque = 18, Categoria = "Feminino", Tamanho = "M", Cor = "Rosa", ImagemUrl = "/images/pijama3.jpg" },
                    new Produto { Nome = "Pijama Victoria Secrets", Descricao = "Pijama sofisticado com detalhe delicado, ideal para quem busca estilo e conforto.", Preco = 119.90m, Estoque = 10, Categoria = "Feminino", Tamanho = "P", Cor = "Preto", ImagemUrl = "/images/pijama4.jpg" }
                };

                foreach (var produto in seedProdutos)
                {
                    var existente = context.Produtos.FirstOrDefault(p => p.Nome == produto.Nome);
                    if (existente == null)
                        context.Produtos.Add(produto);
                    else
                    {
                        existente.Descricao = produto.Descricao;
                        existente.Preco = produto.Preco;
                        existente.Estoque = produto.Estoque;
                        existente.Categoria = produto.Categoria;
                        existente.Tamanho = produto.Tamanho;
                        existente.Cor = produto.Cor;
                        existente.ImagemUrl = produto.ImagemUrl;
                    }
                }

                context.SaveChanges();
            }
        }
    }
}
