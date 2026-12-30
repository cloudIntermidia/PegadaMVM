using SQLite;

namespace PegadaMVM.Models;

/// <summary>
/// Espelha a tabela real TBT_USUARIO (ver Resources/Raw/DDL/init.sql) - mesma tabela que o
/// motor de Sincronizacao promove. TBT_USUARIO nao guarda o nome de exibicao - vem de
/// TBT_PESSOA via CodPessoa (ver DatabaseService.BuscarUsuarioPorLoginAsync), por isso Nome aqui e
/// so um campo auxiliar preenchido a parte, nao mapeado pela coluna nenhuma.
/// </summary>
[Table("TBT_USUARIO")]
public class Usuario
{
	[PrimaryKey]
	public int CodUsuario { get; set; }

	public string CodPessoa { get; set; } = string.Empty;

	public string Login { get; set; } = string.Empty;

	public string Senha { get; set; } = string.Empty;

	/// <summary>MD5 (hexadecimal maiusculo) da senha. Quando preenchida, vale no lugar de Senha - ver UsuarioService.</summary>
	public string? SenhaCripto { get; set; }

	public int IndAtivo { get; set; }

	/// <summary>Quem controla comissao nao ve a coluna de comissao dos pedidos.</summary>
	public bool IndControleComissao { get; set; }


	public string? CodTabelaPreco { get; set; }

	public string? CodMarca { get; set; }

	public string? TipoMercado { get; set; }

	[Ignore]
	public string Nome { get; set; } = string.Empty;

	/// <summary>
	/// Igual a Nome - nao vem de TBT_USUARIO, vem de TBT_PESSOA via CodPessoa (ver
	/// DatabaseService.BuscarUsuarioPorLoginAsync). Usado pela busca de clientes (ClienteService) pra
	/// decidir a regra de visibilidade (vendedor x gerente) - mesmo campo que a referencia
	/// consulta em Session.USUARIO_LOGADO.CodTipoPessoa.
	/// </summary>
	[Ignore]
	public string CodTipoPessoa { get; set; } = string.Empty;

	/// <summary>Representante do preposto (CodTipoPessoa = "3"), por TBT_MARCA_CLIENTE.</summary>
	[Ignore]
	public string? CodRepresentantePreposto { get; set; }

	/// <summary>A pessoa tem centro de distribuicao proprio (TBT_PESSOA_CD).</summary>
	[Ignore]
	public bool IsPessoaCD { get; set; }

	/// <summary>De quem sao os CDs que valem para a pronta entrega: o preposto sem CD usa os do representante.</summary>
	[Ignore]
	public string CodPessoaCD => CodTipoPessoa == "3" && !IsPessoaCD ? CodRepresentantePreposto ?? CodPessoa : CodPessoa;
}
