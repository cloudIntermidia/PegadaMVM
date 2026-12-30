using System.ComponentModel;
using Microsoft.Maui.Layouts;
using PegadaMVM.Behaviors;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Janela "Informacoes" do pedido (400 x 430), por cima da tela de Pedidos.</summary>
public class InformacoesPedidoView : ContentView
{
	private readonly PedidoViewModel _viewModel;
	private readonly AbsoluteLayout _quadro = new();

	public InformacoesPedidoView(PedidoViewModel viewModel)
	{
		_viewModel = viewModel;
		IsVisible = false;
		Content = new Grid
		{
			BackgroundColor = Color.FromArgb("#80000000"),
			Children =
			{
				new Border
				{
					WidthRequest = Px(400),
					HeightRequest = Px(430),
					BackgroundColor = Color.FromArgb("#EFEFF4"),
					StrokeThickness = 0,
					StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
					Content = _quadro,
				},
			},
		};
		viewModel.PropertyChanged += AoMudar;
	}

	private static double Px(double medida) => Math.Round(medida * EscalaTela.Fator, 1);

	private void AoMudar(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName != nameof(PedidoViewModel.Informacoes))
			return;

		IsVisible = _viewModel.Informacoes is not null;
		_quadro.Clear();
		if (_viewModel.Informacoes is { } info)
			Montar(info);
	}

	private void Montar(InformacoesPedido info)
	{
		var voltar = Texto(Traducao.Instancia["PedidoTela_Global_Voltar"], 14, 11, 90, 21, 17);
		voltar.TextColor = Color.FromArgb("#007AFF");
		voltar.GestureRecognizers.Add(new TapGestureRecognizer { Command = _viewModel.FecharInformacoesCommand });
		Texto(Traducao.Instancia["PedidoTela_InfoPedido_Info"], 100, 11, 200, 21, 17).HorizontalTextAlignment = TextAlignment.Center;

		(string Chave, string? Valor)[] linhas =
		[
			("PedCliente", _viewModel.PedidoSelecionado?.Numero),
			("Prazo", info.CondicaoPagamento),
			("DiasBonif", info.DiasBonificacao),
			("Semana", info.Semana),
			("Transp", info.Transportadora),
			("Redesp", info.Redespacho),
		];
		for (var i = 0; i < linhas.Length; i++)
		{
			Rotulo(linhas[i].Chave, 20, 54 + i * 25, 138);
			Texto(OuTraco(linhas[i].Valor), 159, 54 + i * 25, 221, 21, 12);
		}

		Chave("FatParc", info.FatParcial, 20, 222);
		Chave("PrecoLiq", info.PrecoLiquido, 226, 222);
		Chave("FatAntec", info.FatAntecipado, 20, 262);
		if (info.FatAntecipado)
		{
			Rotulo("DiasFatAntec", 38, 296, 162).HorizontalTextAlignment = TextAlignment.End;
			Texto(string.IsNullOrWhiteSpace(info.DiasFatAntecipado) ? "0" : info.DiasFatAntecipado, 207, 296, 150, 21, 12);
		}

		Rotulo("Obser", 20, 348, 360);
		var observacoes = new ScrollView
		{
			BackgroundColor = Color.FromArgb("#99FFFFFF"),
			Content = new Label { Text = OuTraco(info.Observacoes), FontSize = Px(12), TextColor = Colors.Black },
		};
		Colocar(observacoes, 20, 369, 360, 61);
	}

	private static string OuTraco(string? valor) => string.IsNullOrWhiteSpace(valor) ? "-" : valor;

	private void Colocar(View view, double x, double y, double largura, double altura)
	{
		AbsoluteLayout.SetLayoutBounds(view, new Rect(Px(x), Px(y), Px(largura), Px(altura)));
		_quadro.Add(view);
	}

	private Label Texto(string texto, double x, double y, double largura, double altura, double fonte)
	{
		var rotulo = new Label { Text = texto, FontSize = Px(fonte), TextColor = Colors.Black, VerticalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.TailTruncation };
		Colocar(rotulo, x, y, largura, altura);
		return rotulo;
	}

	private Label Rotulo(string chave, double x, double y, double largura)
	{
		var rotulo = Texto(Traducao.Instancia[$"PedidoTela_InfoPedido_{chave}"], x, y, largura, 21, 12);
		rotulo.FontAttributes = FontAttributes.Bold;
		return rotulo;
	}

	/// <summary>So mostra: nao muda ao tocar.</summary>
	private void Chave(string chave, bool ligada, double x, double y)
	{
		var controle = new Switch { IsToggled = ligada, OnColor = Color.FromArgb("#2B77C6"), InputTransparent = true };
		AbsoluteLayout.SetLayoutBounds(controle, new Rect(Px(x), Px(y), 51, 31));
		_quadro.Add(controle);
		Rotulo(chave, x + 57, y + 5, 140);
	}
}
