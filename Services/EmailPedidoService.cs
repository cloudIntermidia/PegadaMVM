using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using MauiEmail = Microsoft.Maui.ApplicationModel.Communication.Email;

namespace PegadaMVM.Services;

/// <summary>Abre o e-mail do iPad com o PDF dos pedidos anexado (PedidoEmailAutomatico do PegadaMV).</summary>
public class EmailPedidoService(ContatoService contatoService, RelatorioPedidoService relatorioService)
{
	private const string Sistema = "Pegada";

	/// <summary>Depois da transmissao: pergunta se manda para quem recebe copia do pedido.</summary>
	public async Task OferecerAsync(IReadOnlyList<Carrinho> pedidos, Func<string, Func<Task>, Task> comEspera)
	{
		var textos = TextosEmail.Atual;
		var emails = new List<string>();
		foreach (var codCliente in pedidos.Select(p => p.CodPessoaCliente).Distinct())
			Juntar(emails, await contatoService.BuscarEmailsCopiaPedidoAsync(codCliente));

		if (emails.Count == 0)
			await Dialogo.AvisarAsync(textos.EmailNaoEncontrado, textos.TituloTransmissao);
		else if (await Dialogo.PerguntarAsync($"{textos.PerguntaEnviar} {string.Join("; ", emails)} ?", textos.TituloTransmissao, textos.Enviar, textos.Nao))
			await ComporAsync(pedidos, emails, textos, textos.TituloTransmissao, comEspera);
	}

	/// <summary>
	/// Botao "Enviar por E-mail": sem pergunta, para o e-mail do cliente e os contatos do primeiro pedido. Abre mesmo sem
	/// destinatario.
	/// </summary>
	public async Task AbrirAsync(IReadOnlyList<Carrinho> pedidos, Func<string, Func<Task>, Task> comEspera)
	{
		var textos = TextosEmail.Atual;
		var emails = new List<string>();
		Juntar(emails, (pedidos[0].Email ?? string.Empty).Split(';'));
		Juntar(emails, await contatoService.BuscarEmailsCopiaPedidoAsync(pedidos[0].CodPessoaCliente));
		await ComporAsync(pedidos, emails, textos, textos.Atencao, comEspera);
	}

	/// <summary>Para os enderecos digitados na impressao.</summary>
	public Task EnviarParaAsync(IReadOnlyList<Carrinho> pedidos, string enderecos, Func<string, Func<Task>, Task> comEspera)
	{
		var textos = TextosEmail.Atual;
		var emails = new List<string>();
		Juntar(emails, enderecos.Split([';', ',', '\n', '\r', ' ']));
		return ComporAsync(pedidos, emails, textos, textos.Atencao, comEspera);
	}

	private static void Juntar(List<string> emails, IEnumerable<string> novos)
	{
		foreach (var email in novos.Select(e => e.Trim()).Where(e => e.Length > 0))
			if (!emails.Contains(email, StringComparer.OrdinalIgnoreCase))
				emails.Add(email);
	}

	private async Task ComporAsync(IReadOnlyList<Carrinho> pedidos, List<string> emails, TextosEmail textos, string titulo, Func<string, Func<Task>, Task> comEspera)
	{
		try
		{
			if (!MauiEmail.Default.IsComposeSupported)
			{
				await Dialogo.AvisarAsync(textos.EmailNaoConfigurado, titulo);
				return;
			}

			var pdf = string.Empty;
			await comEspera(textos.GerandoPdf, async () => pdf = await relatorioService.GerarAsync(pedidos));

			var codigos = string.Join(" ", pedidos.Select(p => string.IsNullOrEmpty(p.CodPedido) ? p.CodCarrinho : p.CodPedido));
			var mensagem = new EmailMessage
			{
				Subject = $"{Sistema} - {textos.RecebemosSeuPedido} {codigos}",
				Body = textos.Corpo(codigos, Sistema),
				BodyFormat = EmailBodyFormat.PlainText,
				To = emails,
			};
			mensagem.Attachments!.Add(new EmailAttachment(pdf));
			await MauiEmail.Default.ComposeAsync(mensagem);
		}
		catch (FeatureNotSupportedException)
		{
			await Dialogo.AvisarAsync(textos.EmailNaoConfigurado, titulo);
		}
	}

	/// <summary>Textos do Localizable.strings do PegadaIOS, que nao estao nos arquivos de traducao do PegadaMV.</summary>
	private sealed record TextosEmail(
		string TituloTransmissao, string PerguntaEnviar, string EmailNaoEncontrado, string Enviar, string Nao, string RecebemosSeuPedido,
		string Prezado, string RecebemosPedido, string ConformeAnexo, string EmailNaoConfigurado, string GerandoPdf, string Atencao)
	{
		public static TextosEmail Atual => Traducao.Instancia.Idioma switch
		{
			"en" => Ingles,
			"es" => Espanhol,
			_ => Portugues,
		};

		/// <summary>Em portugues o corpo nao cita os numeros.</summary>
		public string Corpo(string codigos, string assinatura) => this == Portugues
			? $"{Prezado}\n\n    {RecebemosPedido} {ConformeAnexo}.\n\n{assinatura}"
			: $"{Prezado},\n\n    {codigos} {RecebemosPedido}, {ConformeAnexo}.\n\n{assinatura}";

		private static readonly TextosEmail Portugues = new(
			"Transmissão do Pedido",
			"Deseja enviar esse pedido em PDF para o e-mail",
			"Não foi encontrado email para o cliente do pedido",
			"Enviar",
			"Não",
			"Recebemos seu pedido número",
			"Prezado cliente, Informamos que seu pedido da PEGADA foi recebido com sucesso.",
			"ATENÇÃO-Para evitar qualquer tipo de problema na entrega, favor revisar em sua cópia de pedido as seguintes informações: Endereço da loja, Preços, Prazo, Modelos e Quantidades. Caso note alguma divergência informe o seu representante comercial.",
			"\n\nObrigado. Calçados Pegada Nordeste LTDA",
			"Não foi possível enviar o e-mail. Verifique a configuração de e-mail do seu iPad!",
			"Gerando PDF",
			"Atenção");

		private static readonly TextosEmail Ingles = new(
			"Broadcasting order",
			"Do you want to send this order in PDF format to the email address",
			"No email found for the order customer",
			"Send",
			"No",
			"We have received your order number",
			"Dear Customer",
			" we have received your order number, following order attached",
			"see attached",
			"Could not send the e-mail. Check the e-mail configuration of your iPad!",
			"Generating PDF",
			"Attention");

		private static readonly TextosEmail Espanhol = new(
			"Transmitir el pedido",
			"¿Quieres enviar este pedido en formato PDF a la dirección de correo electrónico",
			"No se encontró ningún correo electrónico para el cliente del pedido",
			"Enviar",
			"No",
			"Recibimos su pedido de número",
			"Estimado Cliente",
			"Recibimos su pedido de número",
			"conforme anexo",
			"No se pudo enviar el correo. ¡Verifique la configuración de correo de su iPad!",
			"Generando PDF",
			"Atención");
	}
}
