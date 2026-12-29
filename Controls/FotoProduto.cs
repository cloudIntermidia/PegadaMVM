using PegadaMVM.Services;

namespace PegadaMVM.Controls;

/// <summary>
/// Foto de um produto lida do banco so quando a celula aparece. A celula e reaproveitada na rolagem: ao
/// trocar de codigo a foto anterior sai na hora e a leitura que chegar atrasada e descartada.
/// </summary>
public class FotoProduto : Grid
{
	public static readonly BindableProperty CodigoProperty =
		BindableProperty.Create(nameof(Codigo), typeof(string), typeof(FotoProduto), null,
			propertyChanged: (view, _, _) => ((FotoProduto)view).Carregar());

	private readonly Image _semFoto = new() { Source = "imagem_nao_disponivel.png", Aspect = Aspect.AspectFit };
	private readonly Image _foto = new() { Aspect = Aspect.AspectFit };

	public FotoProduto()
	{
		InputTransparent = true;
		Add(_semFoto);
		Add(_foto);
	}

	/// <summary>Em pixels; maior nas telas de card grande. Definir antes do Codigo.</summary>
	public int MaiorLado { get; set; } = CatalogoService.AlturaMiniatura;

	public string? Codigo
	{
		get => (string?)GetValue(CodigoProperty);
		set => SetValue(CodigoProperty, value);
	}

	private async void Carregar()
	{
		var codigo = Codigo;
		_foto.Source = null;
		_semFoto.IsVisible = true;

		if (string.IsNullOrEmpty(codigo) || IPlatformApplication.Current?.Services.GetService<CatalogoService>() is not { } catalogo)
			return;

		try
		{
			var imagem = await catalogo.ObterImagemAsync(codigo, MaiorLado);
			if (imagem is null || codigo != Codigo)
				return;

			_foto.Source = imagem;
			_semFoto.IsVisible = false;
		}
		catch (Exception ex)
		{
			// Uma foto com problema nao pode derrubar a grade: fica a "imagem nao disponivel".
			System.Diagnostics.Debug.WriteLine($"Foto {codigo}: {ex.Message}");
		}
	}
}
