using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LunarPijamas.Data;
using LunarPijamas.Models;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using System.Linq;

namespace LunarPijamas.Controllers
{
    // ─────────────────────────────────────────────
    // HELPER: verifica se a sessão atual é de admin
    // ─────────────────────────────────────────────
    public static class AdminHelper
    {
        public static bool IsAdmin(IHttpContextAccessor ctx)
            => ctx.HttpContext?.Session.GetString("AdminLogado") == "true";
    }

    // ─────────────────────────────────────────────
    // HOME CONTROLLER
    // ─────────────────────────────────────────────
    public class HomeController : Controller
    {
        private readonly LunarDbContext _context;
        public HomeController(LunarDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var produtos = await _context.Produtos.OrderByDescending(p => p.Id).Take(6).ToListAsync();
            return View(produtos);
        }
    }

    // ─────────────────────────────────────────────
    // ADMIN CONTROLLER
    // ─────────────────────────────────────────────
    public class AdminController : Controller
    {
        private readonly LunarDbContext _context;
        public AdminController(LunarDbContext context) => _context = context;

        private bool IsAdminLogado() => HttpContext.Session.GetString("AdminLogado") == "true";

        // ── GET /Admin/Login ─────────────────────
        public IActionResult Login()
        {
            if (IsAdminLogado()) return RedirectToAction("Index", "Dashboard");
            return View();
        }

        // ── POST /Admin/Login ────────────────────
        [HttpPost]
        public async Task<IActionResult> Login(string email, string senha)
        {
            var admin = await _context.Admins.FirstOrDefaultAsync(
                a => a.Email == email.Trim().ToLower() && a.Senha == senha);

            if (admin == null)
            {
                ViewBag.Error = "E-mail ou senha inválidos.";
                return View();
            }

            HttpContext.Session.SetString("AdminLogado", "true");
            HttpContext.Session.SetString("AdminEmail", admin.Email);
            TempData["Success"] = "Bem-vindo, administrador!";
            return RedirectToAction("Index", "Dashboard");
        }

        // ── GET /Admin/Logout ────────────────────
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("AdminLogado");
            HttpContext.Session.Remove("AdminEmail");
            return RedirectToAction("Login");
        }
    }

    // ─────────────────────────────────────────────
    // PRODUTOS CONTROLLER
    // ─────────────────────────────────────────────
    public class ProdutosController : Controller
    {
        private readonly LunarDbContext _context;
        public ProdutosController(LunarDbContext context) => _context = context;

        private bool IsAdmin() => HttpContext.Session.GetString("AdminLogado") == "true";

        public async Task<IActionResult> Index(string busca, string categoria, string tamanho, string cor, decimal? precoMax)
        {
            var query = _context.Produtos.AsQueryable();

            if (!string.IsNullOrEmpty(busca))
                query = query.Where(p => p.Nome.Contains(busca));
            if (!string.IsNullOrEmpty(categoria))
                query = query.Where(p => p.Categoria == categoria);
            if (!string.IsNullOrEmpty(tamanho))
                query = query.Where(p => p.Tamanho == tamanho);
            if (!string.IsNullOrEmpty(cor))
                query = query.Where(p => p.Cor == cor);
            if (precoMax.HasValue)
                query = query.Where(p => p.Preco <= precoMax.Value);

            ViewBag.Busca = busca;
            ViewBag.Categoria = categoria;
            ViewBag.Tamanho = tamanho;
            ViewBag.Cor = cor;
            ViewBag.PrecoMax = precoMax;

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var produto = await _context.Produtos.FirstOrDefaultAsync(m => m.Id == id);
            if (produto == null) return NotFound();
            return View(produto);
        }

        // ── Somente Admin ────────────────────────
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Admin");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Produto produto)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Admin");
            if (ModelState.IsValid)
            {
                _context.Add(produto);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(produto);
        }

        public async Task<IActionResult> Edit(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Admin");
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null) return NotFound();
            return View(produto);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Produto produto)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Admin");
            if (id != produto.Id) return BadRequest();
            if (!ModelState.IsValid) return View(produto);

            var produtoExistente = await _context.Produtos.FindAsync(id);
            if (produtoExistente == null) return NotFound();

            produtoExistente.Nome = produto.Nome;
            produtoExistente.Descricao = produto.Descricao;
            produtoExistente.Preco = produto.Preco;
            produtoExistente.Estoque = produto.Estoque;
            produtoExistente.Categoria = produto.Categoria;
            produtoExistente.Tamanho = produto.Tamanho;
            produtoExistente.Cor = produto.Cor;
            produtoExistente.ImagemUrl = produto.ImagemUrl;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Produto atualizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Admin");

            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null) return NotFound();

            var itensVinculados = await _context.ItensVenda.Where(iv => iv.ProdutoId == id).ToListAsync();
            if (itensVinculados.Any())
                _context.ItensVenda.RemoveRange(itensVinculados);

            _context.Produtos.Remove(produto);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Produto \"{produto.Nome}\" removido com sucesso.";
            return RedirectToAction("Index", "Dashboard");
        }
    }

    // ─────────────────────────────────────────────
    // CARRINHO CONTROLLER
    // ─────────────────────────────────────────────
    public class CarrinhoController : Controller
    {
        private readonly LunarDbContext _context;
        public CarrinhoController(LunarDbContext context) => _context = context;

        private List<ItemVenda> GetCarrinho()
        {
            var sessionData = HttpContext.Session.GetString("Carrinho");
            return sessionData == null ? new List<ItemVenda>() : JsonSerializer.Deserialize<List<ItemVenda>>(sessionData)!;
        }

        private void SaveCarrinho(List<ItemVenda> carrinho)
        {
            HttpContext.Session.SetString("Carrinho", JsonSerializer.Serialize(carrinho));
        }

        public IActionResult Index()
        {
            var carrinho = GetCarrinho();
            return View(carrinho);
        }

        public async Task<IActionResult> Adicionar(int id)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null) return NotFound();

            var carrinho = GetCarrinho();
            var item = carrinho.FirstOrDefault(i => i.ProdutoId == id);

            if (item == null)
                carrinho.Add(new ItemVenda { ProdutoId = id, Produto = produto, Quantidade = 1, PrecoUnitario = produto.Preco });
            else
                item.Quantidade++;

            SaveCarrinho(carrinho);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Remover(int id)
        {
            var carrinho = GetCarrinho();
            var item = carrinho.FirstOrDefault(i => i.ProdutoId == id);
            if (item != null) carrinho.Remove(item);
            SaveCarrinho(carrinho);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult AumentarQtd(int id)
        {
            var carrinho = GetCarrinho();
            var item = carrinho.FirstOrDefault(i => i.ProdutoId == id);
            if (item != null) item.Quantidade++;
            SaveCarrinho(carrinho);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult DiminuirQtd(int id)
        {
            var carrinho = GetCarrinho();
            var item = carrinho.FirstOrDefault(i => i.ProdutoId == id);
            if (item != null) { item.Quantidade--; if (item.Quantidade <= 0) carrinho.Remove(item); }
            SaveCarrinho(carrinho);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Limpar()
        {
            HttpContext.Session.Remove("Carrinho");
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            var clienteId = HttpContext.Session.GetInt32("ClienteId");
            if (clienteId == null) { TempData["Error"] = "Faça login para finalizar a compra."; return RedirectToAction("Login", "Clientes"); }
            var carrinho = GetCarrinho();
            if (!carrinho.Any()) return RedirectToAction("Index", "Produtos");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ActionName("Checkout")]
        public async Task<IActionResult> CheckoutPost(string metodoPagamento, string? numeroCartao, string? nomeTitular, string? validade, string? cvv)
        {
            var clienteId = HttpContext.Session.GetInt32("ClienteId");
            if (clienteId == null) { TempData["Error"] = "Faça login para finalizar a compra."; return RedirectToAction("Login", "Clientes"); }

            var carrinho = GetCarrinho();
            if (!carrinho.Any()) return RedirectToAction("Index", "Produtos");

            if (metodoPagamento == "cartao" && (
                string.IsNullOrWhiteSpace(numeroCartao) || string.IsNullOrWhiteSpace(nomeTitular) ||
                string.IsNullOrWhiteSpace(validade) || string.IsNullOrWhiteSpace(cvv)))
            {
                TempData["Error"] = "Preencha todos os dados do cartão de crédito.";
                return RedirectToAction(nameof(Index));
            }

            var venda = new Venda
            {
                ClienteId = clienteId.Value,
                Total = carrinho.Sum(i => i.Quantidade * i.PrecoUnitario),
                DataVenda = DateTime.Now
            };

            var cliente = await _context.Clientes.FindAsync(clienteId.Value);
            venda.EnderecoEntrega = cliente?.Endereco ?? string.Empty;

            foreach (var item in carrinho)
            {
                var produto = await _context.Produtos.FindAsync(item.ProdutoId);
                if (produto!.Estoque < item.Quantidade) { TempData["Error"] = $"Estoque insuficiente para {produto.Nome}"; return RedirectToAction(nameof(Index)); }
                produto.Estoque -= item.Quantidade;
                venda.Itens.Add(new ItemVenda { ProdutoId = item.ProdutoId, Quantidade = item.Quantidade, PrecoUnitario = item.PrecoUnitario });
            }

            _context.Vendas.Add(venda);
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove("Carrinho");

            ViewBag.VendaId = venda.Id;
            ViewBag.MetodoPagamento = metodoPagamento;
            if (metodoPagamento == "pix")
            {
                var totalStr = venda.Total.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
                ViewBag.PixPayload = $"00020126360014BR.GOV.BCB.PIX0114+5511999999999520400005303986540{totalStr.Length:D2}{totalStr}5802BR5920Lunar Pijamas Loja6008Sao Paulo62070503***6304";
            }
            return View("Sucesso");
        }
    }

    // ─────────────────────────────────────────────
    // CLIENTES CONTROLLER
    // ─────────────────────────────────────────────
    public class ClientesController : Controller
    {
        private readonly LunarDbContext _context;
        public ClientesController(LunarDbContext context) => _context = context;

        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string email, string senha)
        {
            // Verifica se é admin
            var admin = await _context.Admins.FirstOrDefaultAsync(
                a => a.Email == email.Trim().ToLower() && a.Senha == senha);
            if (admin != null)
            {
                HttpContext.Session.SetString("AdminLogado", "true");
                HttpContext.Session.SetString("AdminEmail", admin.Email);
                return RedirectToAction("Index", "Dashboard");
            }

            // Verifica se é cliente
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Email == email && c.Senha == senha);
            if (cliente != null)
            {
                HttpContext.Session.SetInt32("ClienteId", cliente.Id);
                HttpContext.Session.SetString("ClienteNome", cliente.Nome);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "E-mail ou senha inválidos";
            return View();
        }

        public IActionResult Cadastro() => View();

        [HttpPost]
        public async Task<IActionResult> Cadastro(Cliente cliente)
        {
            if (ModelState.IsValid)
            {
                _context.Add(cliente);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Login));
            }
            return View(cliente);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }

    // ─────────────────────────────────────────────
    // DASHBOARD CONTROLLER — somente Admin
    // ─────────────────────────────────────────────
    public class DashboardController : Controller
    {
        private readonly LunarDbContext _context;
        public DashboardController(LunarDbContext context) => _context = context;

        private bool IsAdmin() => HttpContext.Session.GetString("AdminLogado") == "true";

        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
            {
                TempData["Error"] = "Acesso restrito. Faça login como administrador.";
                return RedirectToAction("Login", "Admin");
            }

            var totalVendasList = await _context.Vendas.Select(v => v.Total).ToListAsync();
            var totalVendas = totalVendasList.Sum();
            var totalProdutos = await _context.Produtos.CountAsync();
            var totalClientes = await _context.Clientes.CountAsync();
            var estoqueBaixo = await _context.Produtos.Where(p => p.Estoque < 5).ToListAsync();

            var maisVendidos = await _context.ItensVenda
                .GroupBy(i => i.Produto.Nome)
                .Select(g => new { Nome = g.Key, Total = g.Sum(i => i.Quantidade) })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToListAsync();

            var produtosComVendas = await _context.ItensVenda
                .Select(iv => iv.ProdutoId)
                .Distinct()
                .ToListAsync();

            ViewBag.TotalVendas = totalVendas;
            ViewBag.TotalProdutos = totalProdutos;
            ViewBag.TotalClientes = totalClientes;
            ViewBag.EstoqueBaixo = estoqueBaixo;
            ViewBag.MaisVendidos = maisVendidos;
            ViewBag.ProdutosComVendas = produtosComVendas;
            ViewBag.Produtos = await _context.Produtos.OrderByDescending(p => p.Id).ToListAsync();

            return View();
        }
    }
}
