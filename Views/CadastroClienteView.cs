using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.Converters;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>
/// Negocio > Clientes. Frames da CadastroClientePage do PegadaMV (1024 de largura); no iPad maior o bloco todo cresce e a
/// lista de contatos fica com o que sobra da altura.
/// </summary>
public class CadastroClienteView : ContentView
{
	private const double Largura = 1024;
	private const double InicioLista = 492;
	private const double AlturaMinimaLista = 85;
	private const double FolgaAbaixo = 9;
	private const double AlturaLinha = 20;
	private const double LarguraLista = 950;
	private const double MargemLista = 35;

	private static readonly Color Cinza = Color.FromArgb("#D0D0D0");
	private static readonly Color CinzaEscuro = Color.FromArgb("#555555");
	private static readonly Color CinzaCabecalho = Color.FromArgb("#7F7F7F");
	private static readonly Color CorBalao = Color.FromArgb("#F7F7F7");

	private readonly ClientesViewModel _viewModel;
	private readonly Grid _raiz = new() { BackgroundColor = Cinza };
	private readonly AbsoluteLayout _bloco = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Start };
	private readonly Grid _tabela = new() { BackgroundColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Start };
	private readonly CollectionView _contatos;
	private readonly CollectionView _contatosGrupo;
	private readonly AbsoluteLayout _menu = new() { IsVisible = false };
	private readonly BoxView _seta = new() { Color = CorBalao, Rotation = 45 };
	private readonly Border _balao;
	private readonly Dictionary<CollectionView, double> _rolagem = [];

	private double _fator;
	private ContatoCliente? _contatoDoMenu;

	public CadastroClienteView(ClientesViewModel viewModel)
	{
		BindingContext = _viewModel = viewModel;

		CriarTopo();
		CriarQuadro();
		CriarCabecalhoContatos();
		_contatos = CriarLista(nameof(ClientesViewModel.Contatos));
		_contatosGrupo = CriarLista(nameof(ClientesViewModel.ContatosGrupo));
		_contatosGrupo.IsVisible = false;
		_tabela.Add(_contatos);
		_tabela.Add(_contatosGrupo);
		_balao = CriarMenu();

		_raiz.Add(_bloco);
		_raiz.Add(_tabela);
		_raiz.Add(_menu);
		_raiz.Add(new EsperaView { BindingContext = viewModel.Espera });
		_raiz.SizeChanged += (_, _) => Ajustar();
		Content = _raiz;

		viewModel.IniciarCommand.Execute(null);
	}

	private static string T(string chave) => Traducao.Instancia[chave];

	private void Ajustar()
	{
		if (_raiz.Width <= 0 || _raiz.Height <= 0)
			return;

		var fator = Math.Max(1, Math.Min(_raiz.Width / Largura, _raiz.Height / (InicioLista + AlturaMinimaLista)));
		_menu.IsVisible = false;
		_tabela.HeightRequest = Math.Max(AlturaMinimaLista * fator, _raiz.Height - (InicioLista + FolgaAbaixo) * fator);
		if (Math.Abs(fator - _fator) < 0.001)
			return;

		_fator = fator;
		_bloco.WidthRequest = Largura * fator;
		_bloco.HeightRequest = InicioLista * fator;
		EscalaQuadro.Aplicar(_bloco, fator);

		// A lista (35 a 985) nao fica no meio do bloco de 1024.
		_tabela.WidthRequest = LarguraLista * fator;
		_tabela.Margin = new Thickness(0, InicioLista * fator, 0, 0);
		_tabela.TranslationX = (MargemLista + LarguraLista / 2 - Largura / 2) * fator;
		_contatos.ItemTemplate = _contatosGrupo.ItemTemplate = new DataTemplate(CriarLinha);
	}

	// ------------------------------------------------------------------ Pecas

	private static T Em<T>(AbsoluteLayout quadro, T view, double x, double y, double largura, double altura = 17) where T : View
	{
		AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, largura, altura));
		quadro.Add(view);
		return view;
	}

	private static void Rotulo(AbsoluteLayout quadro, string chave, double x, double y, double largura, TextAlignment alinhamento = TextAlignment.End) =>
		Em(quadro, new Label
		{
			Text = T(chave),
			FontSize = 14,
			FontAttributes = FontAttributes.Bold,
			TextColor = Colors.Black,
			HorizontalTextAlignment = alinhamento,
			VerticalTextAlignment = TextAlignment.Center,
			LineBreakMode = LineBreakMode.TailTruncation,
		}, x, y, largura);

	private static void Valor(AbsoluteLayout quadro, string campo, double x, double y, double largura, double fonte = 17, string? formato = null)
	{
		var valor = new Label
		{
			FontSize = fonte,
			TextColor = Colors.Black,
			VerticalTextAlignment = TextAlignment.Center,
			LineBreakMode = LineBreakMode.TailTruncation,
		};
		valor.SetBinding(Label.TextProperty, new Binding($"{nameof(ClientesViewModel.Ficha)}.{campo}", stringFormat: formato));
		Em(quadro, valor, x, y, largura);
	}

	private static void Titulo(AbsoluteLayout quadro, string chave, double x, double y, double largura) =>
		Em(quadro, new Label { Text = T(chave), FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = CinzaEscuro, VerticalTextAlignment = TextAlignment.Center }, x, y, largura, 20);

	private static void Indicador(AbsoluteLayout quadro, string? campo, string chave, double x, double xRotulo, double largura)
	{
		var caixa = new Image { Aspect = Aspect.AspectFit, Source = "g_check_off.png" };
		if (campo is not null)
			caixa.SetBinding(Image.SourceProperty, new Binding($"{nameof(ClientesViewModel.Ficha)}.{campo}", converter: new BoolParaImagemConverter(), converterParameter: "g_check_off.png,g_check_on.png"));
		Em(quadro, caixa, x, 372, 17);
		Rotulo(quadro, chave, xRotulo, 372, largura, TextAlignment.Start);
	}

	private Label Botao(ICommand comando, double x, double y, double largura, double altura, double fonte = 15)
	{
		var texto = new Label
		{
			FontSize = fonte,
			TextColor = CinzaEscuro,
			HorizontalTextAlignment = TextAlignment.Center,
			VerticalTextAlignment = TextAlignment.Center,
			LineBreakMode = LineBreakMode.TailTruncation,
			InputTransparent = true,
		};
		var botao = new Border
		{
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 5 },
			Content = texto,
		};
		botao.GestureRecognizers.Add(new TapGestureRecognizer { Command = comando });
		Em(_bloco, botao, x, y, largura, altura);
		return texto;
	}

	// ------------------------------------------------------------------ Topo e quadro do cliente

	private void CriarTopo()
	{
		var cliente = Botao(_viewModel.AbrirClienteCommand, 47, 3, 472, 30, 12);
		cliente.MaxLines = 2;
		cliente.SetBinding(Label.TextProperty, new Binding(nameof(ClientesViewModel.TextoCliente)));

		foreach (var (chave, comando, x) in new[]
		{
			("PegCadClienteBtnEditarCadastro", (ICommand)_viewModel.EditarCommand, 541.0),
			("EdicaoAtendimentoBtnTransmitirCliente", _viewModel.TransmitirCommand, 730.0),
		})
		{
			var texto = Botao(comando, x, 3, 163, 30);
			texto.Text = T(chave);
			((View)texto.Parent).SetBinding(IsVisibleProperty, new Binding(nameof(ClientesViewModel.MantemCadastro)));
		}
	}

	private void CriarQuadro()
	{
		var q = new AbsoluteLayout();

		Titulo(q, "PegCadClienteLblDadosCliente", 8, 6, 137);
		Rotulo(q, "PegCadClienteLblRazaoSocial", 3, 25, 130);
		Valor(q, nameof(FichaCliente.RazaoSocial), 140, 25, 323);
		Rotulo(q, "PegCadClienteLblNomeFantasia", 464, 25, 110);
		Valor(q, nameof(FichaCliente.NomeFantasia), 575, 25, 334);
		Rotulo(q, "PegCadClienteLblCNPJ", 8, 43, 125);
		Valor(q, nameof(FichaCliente.CnpjTexto), 138, 43, 203);
		Rotulo(q, "PegCadClienteLblIE", 464, 44, 132);
		Valor(q, nameof(FichaCliente.InscricaoEstadual), 597, 44, 190);
		Rotulo(q, "PegCadClienteLblEmailNFE", 10, 61, 122);
		Valor(q, nameof(FichaCliente.EmailTexto), 138, 61, 584);
		Rotulo(q, "PegCadClienteLblRepresentante", 10, 79, 122);
		Valor(q, nameof(FichaCliente.Representante), 138, 79, 404);
		Rotulo(q, "PegCadClienteLblHomePage", 10, 97, 122);
		Valor(q, nameof(FichaCliente.Homepage), 138, 97, 300);
		Rotulo(q, "PegCadClienteLblSuframa", 439, 97, 64);
		Valor(q, nameof(FichaCliente.Suframa), 504, 97, 112);
		Rotulo(q, "PegCadClienteLblValidadeSuframa", 617, 97, 147);
		Valor(q, nameof(FichaCliente.DataValidadeSuframa), 765, 97, 140, formato: "{0:dd/MM/yyyy}");
		Rotulo(q, "PegCadClienteLblRede", 8, 115, 124);
		Valor(q, nameof(FichaCliente.Rede), 135, 115, 629);

		CriarEnderecos(q);

		Titulo(q, "PegCadClienteLblOutros", 8, 235, 84);
		Rotulo(q, "PegCadClienteLblCondPagamentos", 8, 254, 180, TextAlignment.Start);
		Valor(q, nameof(FichaCliente.CondicaoPagamento), 189, 254, 274);
		Rotulo(q, "PegCadClienteLblSitComercial", 510, 254, 136);
		Valor(q, nameof(FichaCliente.Situacao), 652, 254, 102);
		Rotulo(q, "PegCadClienteLblLimiteCredGrupoPed", 8, 282, 200);
		Valor(q, nameof(FichaCliente.LimiteCreditoGrupoTexto), 210, 282, 157);
		Rotulo(q, "PegCadClienteLblLimiteCredGrupoFat", 447, 282, 200);
		Valor(q, nameof(FichaCliente.LimiteCreditoTexto), 652, 282, 124);
		Rotulo(q, "PegCadClienteLblLimiteCredClientePed", 8, 312, 200);
		Valor(q, nameof(FichaCliente.LimiteTotalTexto), 210, 312, 143);
		Rotulo(q, "PegCadClienteLblLimiteCredClienteFat", 447, 312, 200);
		Valor(q, nameof(FichaCliente.LimiteFaturamentoTexto), 652, 312, 141);
		Rotulo(q, "PegCadClienteLblClasseRisco", 8, 340, 113);
		Valor(q, nameof(FichaCliente.ClasseRisco), 122, 340, 809);

		Indicador(q, nameof(FichaCliente.FaturamentoParcial), "PegCadClienteChkFatParcial", 8, 28, 77);
		Indicador(q, nameof(FichaCliente.FaturamentoAntecipado), "PegCadClienteChkFatAntecipado", 126, 146, 109);
		Indicador(q, nameof(FichaCliente.PrecoLiquido), "PegCadClienteChkPrecoLiquido", 269, 287, 95);
		Indicador(q, nameof(FichaCliente.Ativo), "SelecaoClienteStatusAtivo", 394, 413, 36);
		Indicador(q, nameof(FichaCliente.PermiteDigitacao), "PegCadClienteChkPermiteDigitacao", 468, 487, 123);
		// O PegadaIOS e o PegadaMV nunca marcam este.
		Indicador(q, null, "PegCadClienteChkPermiteAjustePreco", 629, 648, 145);
		Indicador(q, nameof(FichaCliente.CreditoLiberado), "PegCadClienteChkCreditoLiberado", 805, 824, 116);

		// Borda branca de 5, por cima do conteudo.
		foreach (var (x, y, largura, altura) in new[] { (0.0, 0.0, 950.0, 5.0), (0, 394, 950, 5), (0, 0, 5, 399), (945, 0, 5, 399) })
			Em(q, new BoxView { Color = Colors.White, InputTransparent = true }, x, y, largura, altura);

		Em(_bloco, new Border { BackgroundColor = Cinza, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = q }, 35, 36, 950, 399);
	}

	private static void CriarEnderecos(AbsoluteLayout quadro)
	{
		var moldura = new AbsoluteLayout();
		var principal = new AbsoluteLayout();
		Rotulo(principal, "PegCadClienteLblRuaAv", 8, 2, 100);
		Valor(principal, "Principal.Endereco", 116, 2, 350);
		Rotulo(principal, "PegCadClienteLblComplemento", 473, 2, 102);
		Valor(principal, "Principal.Complemento", 576, 2, 370, fonte: 12);
		Rotulo(principal, "PegCadClienteLblCidade", 8, 20, 100);
		Valor(principal, "Principal.Cidade", 116, 20, 403);
		Rotulo(principal, "PegCadClienteLblPais", 520, 20, 102);
		Valor(principal, nameof(FichaCliente.Pais), 624, 20, 139);
		Rotulo(principal, "PegCadClienteLblUF", 789, 20, 102);
		Valor(principal, "Principal.UF", 890, 20, 40);
		Rotulo(principal, "PegCadClienteLblTelefone", 8, 37, 100);
		Valor(principal, nameof(FichaCliente.TelefoneTexto), 116, 37, 186);
		Rotulo(principal, "PegCadClienteLblBairro", 309, 37, 81);
		Valor(principal, "Principal.Bairro", 392, 37, 155);
		Rotulo(principal, "PegCadClienteLblCEP", 539, 38, 85);
		Valor(principal, "Principal.CepPontuado", 630, 38, 130);

		var banco = new AbsoluteLayout();
		Rotulo(banco, "PegCadClienteLblCodBancario", 2, 2, 119);
		Valor(banco, nameof(FichaCliente.CodigoBanco), 123, 2, 135);
		Rotulo(banco, "PegCadClienteLblNomeBanco", 247, 2, 120);
		Valor(banco, nameof(FichaCliente.NomeBanco), 368, 2, 225);
		Rotulo(banco, "PegCadClienteLblTipoChavePix", 599, 2, 112);
		Valor(banco, nameof(FichaCliente.TipoChavePix), 714, 2, 228);
		Rotulo(banco, "PegCadClienteLblAgencia", 2, 20, 119);
		Valor(banco, nameof(FichaCliente.AgenciaTexto), 124, 20, 184);
		Rotulo(banco, "PegCadClienteLblContaCorrente", 314, 20, 119);
		Valor(banco, nameof(FichaCliente.ContaTexto), 439, 20, 310);
		Rotulo(banco, "PegCadClienteLblNomeTitular", 0, 40, 152);
		Valor(banco, nameof(FichaCliente.NomeTitularConta), 156, 40, 386);
		Rotulo(banco, "PegCadClienteLblChavePix", 629, 40, 81);
		Valor(banco, nameof(FichaCliente.ChavePix), 714, 40, 236);

		AbsoluteLayout[] paineis =
		[
			principal,
			CriarEndereco("Cobranca", nameof(EnderecoFicha.EnderecoComNumero), nameof(EnderecoFicha.CepTexto)),
			CriarEndereco("Entrega", nameof(EnderecoFicha.Endereco), nameof(EnderecoFicha.CEP)),
			banco,
		];
		foreach (var painel in paineis)
		{
			painel.IsVisible = painel == principal;
			Em(moldura, painel, 1, 34, 950, 60);
		}

		var abas = new ControleSegmentado { Cinza = true };
		abas.DefinirAbas(T("PegCadClienteSegEnderecoPrincipal"), T("PegCadClienteSegEnderecoCobranca"), T("PegCadClienteSegEnderecoEntrega"), T("PegCadClienteSegDadosBancarios"));
		abas.AbaSelecionada += aba =>
		{
			for (var i = 0; i < paineis.Length; i++)
				paineis[i].IsVisible = i == aba;
		};
		Em(moldura, abas, 7, 3, 873, 32);

		Em(quadro, new Border { BackgroundColor = Colors.Transparent, Stroke = Colors.LightGray, StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = moldura }, -5, 135, 960, 100);
	}

	private static AbsoluteLayout CriarEndereco(string endereco, string campoRua, string campoCep)
	{
		var painel = new AbsoluteLayout();
		Rotulo(painel, "PegCadClienteLblRuaAv", 8, 2, 100);
		Valor(painel, $"{endereco}.{campoRua}", 116, 2, 403);
		Rotulo(painel, "PegCadClienteLblComplemento", 520, 2, 102);
		Valor(painel, $"{endereco}.Complemento", 623, 2, 284);
		Rotulo(painel, "PegCadClienteLblCidade", 8, 20, 100);
		Valor(painel, $"{endereco}.Cidade", 116, 20, 403);
		Rotulo(painel, "PegCadClienteLblUF", 520, 20, 102);
		Valor(painel, $"{endereco}.UF", 621, 20, 25);
		Rotulo(painel, "PegCadClienteLblCEP", 678, 20, 85);
		Valor(painel, $"{endereco}.{campoCep}", 769, 20, 130);
		Rotulo(painel, "PegCadClienteLblTelefone", 8, 37, 100);
		Valor(painel, $"{endereco}.Telefone", 116, 37, 193);
		Rotulo(painel, "PegCadClienteLblFax", 310, 37, 29);
		Valor(painel, $"{endereco}.Fax", 340, 37, 179);
		Rotulo(painel, "PegCadClienteLblBairro", 520, 37, 102);
		Valor(painel, $"{endereco}.Bairro", 624, 37, 222);
		return painel;
	}

	// ------------------------------------------------------------------ Contatos

	private void CriarCabecalhoContatos()
	{
		var contatos = CriarCabecalho(("PegCadClienteHeaderNome", 0, 220), ("CatalogoImpressaoEmail", 221, 240), ("PegCadClienteHeaderTelefone", 462, 99),
			("PegCadClienteHeaderCargo", 562, 184), ("PegCadClienteHeaderDataNasc", 747, 87), ("SelecaoClienteHeaderStatus", 835, 115));
		var referencias = CriarCabecalho(("PegCadClienteHeaderReferencia", 0, 292), ("PegCadClienteHeaderContato", 293, 285), ("PegCadClienteHeaderTelefone", 579, 99));
		referencias.IsVisible = false;

		var novo = Botao(_viewModel.NovoContatoCommand, 823, 443, 163, 27);
		novo.Text = T("PegCadClienteBtnNovoContato");

		var abas = new ControleSegmentado { Cinza = true };
		abas.DefinirAbas(T("PegCadClienteSegContatos"), T("PegCadClienteSegContatosGrupo"), T("PegCadClienteSegReferencias"));
		abas.AbaSelecionada += aba =>
		{
			// O PegadaMV ainda nao tem dados de referencias: a lista dessa aba fica vazia.
			_contatos.IsVisible = aba == 0;
			_contatosGrupo.IsVisible = aba == 1;
			contatos.IsVisible = aba != 2;
			referencias.IsVisible = aba == 2;
			novo.Text = T(aba == 2 ? "PegCadClienteBtnNovaReferencia" : "PegCadClienteBtnNovoContato");
		};
		Em(_bloco, abas, 35, 443, 343, 32);
	}

	private AbsoluteLayout CriarCabecalho(params (string Chave, double X, double Largura)[] colunas)
	{
		var cabecalho = new AbsoluteLayout { BackgroundColor = Colors.White };
		foreach (var (chave, x, largura) in colunas)
		{
			Em(cabecalho, new Label
			{
				Text = T(chave),
				FontSize = 14,
				FontAttributes = FontAttributes.Bold,
				TextColor = Colors.White,
				BackgroundColor = CinzaCabecalho,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
				LineBreakMode = LineBreakMode.TailTruncation,
			}, x, 1, largura, 20);
		}

		return Em(_bloco, cabecalho, 35, 471, 950, 21);
	}

	private CollectionView CriarLista(string campo)
	{
		var lista = new CollectionView { BackgroundColor = Colors.White, ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem };
		lista.SetBinding(ItemsView.ItemsSourceProperty, new Binding(campo));
		lista.Scrolled += (_, e) => _rolagem[lista] = e.VerticalOffset;
		return lista;
	}

	private AbsoluteLayout CriarLinha()
	{
		var linha = new AbsoluteLayout { HeightRequest = AlturaLinha * _fator, BackgroundColor = Colors.White };
		void Celula(string campo, double x, double largura, TextAlignment alinhamento = TextAlignment.Center)
		{
			var celula = new Label
			{
				FontSize = 12 * _fator,
				TextColor = Colors.Black,
				HorizontalTextAlignment = alinhamento,
				VerticalTextAlignment = TextAlignment.Center,
				LineBreakMode = LineBreakMode.TailTruncation,
				InputTransparent = true,
			};
			celula.SetBinding(Label.TextProperty, new Binding(campo));
			Em(linha, celula, x * _fator, 0, largura * _fator, AlturaLinha * _fator);
		}

		Celula(nameof(ContatoCliente.Nome), 0, 220, TextAlignment.Start);
		Celula(nameof(ContatoCliente.Email), 221, 240, TextAlignment.Start);
		Celula(nameof(ContatoCliente.TelefoneTexto), 462, 98);
		Celula(nameof(ContatoCliente.Cargo), 562, 182);
		Celula(nameof(ContatoCliente.DataNascimentoTexto), 747, 86);
		Celula(nameof(ContatoCliente.Status), 835, 115);

		linha.Triggers.Add(new DataTrigger(typeof(AbsoluteLayout))
		{
			Binding = new Binding(nameof(ContatoCliente.Selecionado)),
			Value = true,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = Color.FromArgb("#D9D9D9") } },
		});
		ToqueLongo.Adicionar(linha, () => Marcar(linha), () => AbrirMenu(linha));
		return linha;
	}

	private CollectionView ListaAtual => _contatosGrupo.IsVisible ? _contatosGrupo : _contatos;

	private IReadOnlyList<ContatoCliente> ContatosAtuais => _contatosGrupo.IsVisible ? _viewModel.ContatosGrupo : _viewModel.Contatos;

	private void Marcar(View linha)
	{
		foreach (var contato in ContatosAtuais)
			contato.Selecionado = contato == linha.BindingContext;
	}

	// ------------------------------------------------------------------ Menu do toque longo

	private Border CriarMenu()
	{
		var fundo = new BoxView { Color = Color.FromArgb("#01000000") };
		var fechar = new TapGestureRecognizer();
		fechar.Tapped += (_, _) => _menu.IsVisible = false;
		fundo.GestureRecognizers.Add(fechar);
		AbsoluteLayout.SetLayoutBounds(fundo, new Rect(0, 0, 1, 1));
		AbsoluteLayout.SetLayoutFlags(fundo, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.All);

		var opcoes = new Grid { ColumnDefinitions = [new(GridLength.Star), new(1), new(GridLength.Star)] };
		opcoes.Add(CriarOpcao("PedidoTela_Global_Editar", _viewModel.EditarContatoCommand));
		opcoes.Add(new BoxView { Color = Cinza }, 1);
		opcoes.Add(CriarOpcao("PegCadClienteBtnInativarContato", _viewModel.InativarContatoCommand), 2);

		var balao = new Border { BackgroundColor = CorBalao, Stroke = Cinza, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = opcoes };
		_menu.Add(fundo);
		_menu.Add(_seta);
		_menu.Add(balao);
		return balao;
	}

	private Label CriarOpcao(string chave, ICommand comando)
	{
		var opcao = new Label { Text = T(chave), TextColor = Colors.Black, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) =>
		{
			_menu.IsVisible = false;
			comando.Execute(_contatoDoMenu);
		};
		opcao.GestureRecognizers.Add(toque);
		return opcao;
	}

	/// <summary>Balao acima da linha, ou abaixo quando nao cabe; o contato inativo nao tem menu.</summary>
	private void AbrirMenu(View linha)
	{
		if (linha.BindingContext is not ContatoCliente { Excluido: false } contato)
			return;

		var indice = 0;
		while (indice < ContatosAtuais.Count && ContatosAtuais[indice] != contato)
			indice++;

		_contatoDoMenu = contato;
		var alturaBalao = 40 * _fator;
		var folga = 9 * _fator;
		var lado = 14 * _fator;
		var topo = (InicioLista + indice * AlturaLinha) * _fator - _rolagem.GetValueOrDefault(ListaAtual);
		var acima = topo - folga - alturaBalao >= 0;
		var y = acima ? topo - folga - alturaBalao : topo + AlturaLinha * _fator + folga;
		var centro = _raiz.Width / 2 + _tabela.TranslationX;

		foreach (var opcao in ((Grid)_balao.Content!).Children.OfType<Label>())
			opcao.FontSize = 15 * _fator;
		AbsoluteLayout.SetLayoutBounds(_balao, new Rect(centro - 80 * _fator, y, 160 * _fator, alturaBalao));
		AbsoluteLayout.SetLayoutBounds(_seta, new Rect(centro - lado / 2, (acima ? y + alturaBalao : y) - lado / 2, lado, lado));
		_menu.IsVisible = true;
	}
}
