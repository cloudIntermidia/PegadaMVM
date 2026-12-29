-- Schema local do PegadaMVMaui, extraido diretamente do banco real do PegadaMV (app Xamarin
-- do cliente Pegada) - Intermidia.sqlite copiado do container do app no simulador,
-- fornecido pelo Lucas, nao reconstruido a partir do DDL do framework-base. 237
-- tabelas reais: 118 TBT_x (dados reais) + 118 SYNC_x (staging da Sincronizacao, mesma
-- estrutura de cada TBT_x) + AFV_PARAMETRO_SINCRONIZACAO (config local do motor de sync,
-- sem espelho SYNC_ - nunca sincroniza, e so bookkeeping local).

CREATE TABLE IF NOT EXISTS AFV_PARAMETRO_SINCRONIZACAO(
    CodParametro    varchar(20)     NOT NULL,
    Valor           varchar(100)    NULL,
    CONSTRAINT PK_AFV_PARAMETRO_SINCRONIZACAO PRIMARY KEY (CodParametro)
);
CREATE TABLE IF NOT EXISTS TBT_ATENDIMENTO ( 
    CodAtendimento VARCHAR(20) PRIMARY KEY NOT NULL, 
    CodInstalacao VARCHAR(20) NOT NULL,
	CodMarca VARCHAR(8) NOT NULL, 
    CodUsuario NUMERIC(8, 0) NOT NULL, 
    Descricao VARCHAR(50), 
    CodEvento VARCHAR(10), 
    TipoClienteAtendimento VARCHAR(1) NULL,
    IndAberto INTEGER NOT NULL DEFAULT (1), 
    CodTabelaPreco varchar(10) NULL,
    CodCondicaoPagamento VARCHAR(20) NULL,
    CodTransportadora VARCHAR(31) NULL,
    TipoFrete		  VARCHAR(3) NULL,
    PrazoMedio		  Numeric(3,0) NULL,
	PrazoAdicional    Numeric(3,0) NULL,
    PedidoBonificado  VARCHAR(20) NULL,
    CtrlDataOperacao  DATETIME, 
    ID NUMERIC(12, 0)
    , TipoPedido Varchar(20), TipoVenda Varchar(20), ConfiguracaoAtendimento varchar(200), PercentualDesconto1 NUMERIC(10,2), IndPrivateLabel INT, PercentualDesconto2 Numeric(10,2), PercentualDesconto3 Numeric(10,2), IndFechado INT, CodPessoaPreposto VARCHAR(15), CodPessoaRepresentante VARCHAR(40), Markup NUMERIC(10,4), IndAplicaMarkup INT);
CREATE TABLE IF NOT EXISTS TBT_ATENDIMENTO_CLIENTE
(
    CodAtendimento varchar(20) NOT NULL,
    CodPessoaCliente varchar(20) NOT NULL,
    Apelido varchar(100),
    PRIMARY KEY (CodAtendimento, CodPessoaCliente)
 );
CREATE TABLE IF NOT EXISTS TBT_ITEM_ATENDIMENTO(
   CodAtendimento varchar(20) NOT NULL,
   CodProduto varchar(100) NOT NULL,
   CtrlDataOperacao datetime NULL,
   PRIMARY KEY(CodAtendimento, CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_CARRINHO_NIVEL(
    CodCarrinho                    varchar(20)       NOT NULL,
    CodNivel                       varchar(20)       NOT NULL,
	CodAtributo                    varchar(200)      NOT NULL,
    CONSTRAINT PK_TBT_CARRINHO_NIVEL PRIMARY KEY (CodCarrinho,CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS TBT_CARRINHO(
    CodCarrinho                    varchar(20)       NOT NULL,
    CodMarca                       varchar(8)        NOT NULL,
    CodPessoaCliente               varchar(20)       NOT NULL,
    CodPessoaRepresentante         varchar(20)       NULL,
    CodPessoaPreposto              varchar(20)       NULL,
    CodSituacaoPedido              varchar(20)       NOT NULL,
    CodTipoPedido                  varchar(20)       NULL,
    CodUsuario                     numeric(8, 0)     NOT NULL,
    CodCondicaoPagamento           varchar(100)      NULL,
	CodTabelaPreco                 varchar(100)      NULL,
    CodAtendimento                 varchar(20)       NULL,
    DataEmissao                    datetime          NULL,
    DataEntrega                    datetime          NULL,
    QtdTotal                       int               NULL,
    ValorTotal                     numeric(17, 2)    NULL,
    OrdemCompra                    varchar(30)       NULL,
    Observacoes                    varchar(1000)     NULL,
    CodPedido                      varchar(20)       NULL,
    AceitaFaturamentoAntecipado    varchar(1)        NULL,
    CifFob                         varchar(1)        NULL,
	CodDeposito                    varchar(20)       NULL,
    CodPedidoOrigem                varchar(20)       NULL,
    CodInstalacao                  varchar(20)       NULL,
    PercentualDesconto             numeric(5, 2)     NULL,
	PercentualDesconto1            numeric(5, 2)     NULL,
	PercentualDesconto2            numeric(5, 2)     NULL,
	PercentualDesconto3            numeric(5, 2)     NULL,
    ValorTotalLiquido              numeric(17, 2)    NULL,
	PrazoMedio                     numeric(3, 0)     NULL,
	PrazoAdicional                 numeric(3, 0)     NULL,
    PedidoBonificado               varchar(20)       NULL,
	IndNecessitaAprovacao          varchar(20)       NULL,
	AceitaAdicionalFrete           varchar(20)       NULL,
	CtrlDataOperacao               datetime          NULL,
    ID                             numeric(12, 0)    NOT NULL, IndBloqueado numeric(10, 0), CupomChave varchar(50) NULL, CodPedidoDestino varchar(20) NULL, PercentualComissaoRep  NUMERIC(17,2), PercentualComissaoRep2  NUMERIC(17,2), Observacoes1 VARCHAR(1000), IndPrivateLabel INT, IndPedidoMae INT, PedidoMae VARCHAR(50), AceitaFaturamentoParcial VARCHAR(1), IndEmAlocacao INT, CodPoliticaComercial varchar(20) NULL, MotivoCancelamento VARCHAR(1000), JustificativaDesconto VARCHAR(1000), JustificativaDescGer VARCHAR(1000), CodAgrupamentoLinha INT, CodPaisGrade VARCHAR(10), CodLinha VARCHAR(20), CodSemana VARCHAR(10), CodFabrica VARCHAR(10), CodCondicaoEspecial VARCHAR(50), IndPrecoLiquido INT, CodGrupoCliente VARCHAR(30), IsAplicaMarkup INT, Markup NUMERIC(10,4), DiasBonificacao VARCHAR(10), DiasFatAntecipado VARCHAR(10), PercentualDesconto4 numeric(10,4), PercentualDesconto5 numeric(10,4), CodTransportadora VARCHAR(200), ObservacoesSeparacao VARCHAR(200), DataLimite DateTime, CodClienteEntrega VARCHAR(20),
    CONSTRAINT PK_TBT_CARRINHO PRIMARY KEY (CodCarrinho)
);
CREATE TABLE IF NOT EXISTS TBT_CLIENTE(
    CodPessoaCliente             varchar(40)       NOT NULL,
    CodClienteAfv                varchar(20)       NULL,
    RazaoSocial                  varchar(200)      NULL,
    NomeFantasia                 varchar(200)      NULL,
    CNPJ                         varchar(30)       NULL,
    CodGrupoCliente              varchar(30)       NULL,
    CodSituacaoCliente           varchar(10)       NULL,
    CodRedeCliente               varchar(30)       NULL,
    CodCategoriaCliente          varchar(30)       NULL,
    Email                        varchar(200)      NULL,
    EmailNFE                     varchar(200)      NULL,
    Telefone1                    varchar(50)       NULL,
    Telefone2                    varchar(50)       NULL,
    Contato                      varchar(50)       NULL,
    InscricaoEstadual            varchar(30)       NULL,
    DataCadastro                 datetime          NULL,
    DataAlteracao                datetime          NULL,
    UltimoPedido                 varchar(500)      NULL,
    CodClasseRisco               varchar(20)       NULL,
    IndFatParcial                numeric(1, 0)     NULL,
    IndFatAntecipado             numeric(1, 0)     NULL,
    IndPrecoLiquido              numeric(1, 0)     NULL,
    CodCondicaoPagamento         varchar(100)      NULL,
    CodClienteEntrega            varchar(40)       NULL,
    DiasFatAntecipado            numeric(10, 0)    NULL,
    UsaClasseRisco               numeric(1, 0)     NULL,
    CreditoLiberado              numeric(1, 0)     NULL,
    IndAtivo                     numeric(1, 0)     NULL,
    IDExterno                    numeric(20, 0)    NULL,
    PercentualAjustePrecoItem    numeric(5, 2)     NULL,
    PermiteAjustePreco           numeric(1, 0)     NULL,
    CompraPrecoLiquido           numeric(1, 0)     NULL,
    LimiteCredito                numeric(10, 2)    NULL,
    ID                           numeric(12, 0)    NULL,
    CtrlDataOperacao             datetime          NULL, TipoVenda Varchar(100), ValorMinimoFrete NUMERIC(17,2), PercDescFrete numeric(5,2), CodigoSegmento VARCHAR(18), Segmento VARCHAR(50), Licenciamento varchar(1), RestricaoLocal VARCHAR(10), LimiteCreditoTotal NUMERIC(18,4), Prazo VARCHAR(4), DescontoCliente NUMERIC(17,2), PermiteAlterarCondicao INT, IndBloqueioPedido int, IndBloqueioFaturamento int, IndBloqueioExpedicao int, Markup NUMERIC(10,2),
    CONSTRAINT PK_TBT_CLIENTE PRIMARY KEY (CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_CONDICAO_PAGAMENTO(
    CodCondicaoPagamento    varchar(100)      NOT NULL,
    Descricao               varchar(100)      NOT NULL,
    PrazoMedio              numeric(3, 0)     NULL,
    QtdParcela              numeric(3, 0)     NULL,
    ValorMinimoParcela      numeric(10, 2)    NULL,
    DescontoMaximo          numeric(5, 2)     NULL,
    IndAtivo                numeric(1, 0)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL, Acrescimo NUMERIC(10,3),
    CONSTRAINT PK_TBT_CONDICAO_PAGAMENTO PRIMARY KEY (CodCondicaoPagamento)
);
CREATE TABLE IF NOT EXISTS TBT_CONTATO(
    CodPessoaCliente    varchar(40)       NOT NULL,
    SeqContato          numeric(10, 0)    NOT NULL,
    Nome                varchar(100)      NOT NULL,
    DataNascimento      datetime          NULL,
    Email               varchar(100)      NULL,
    Cargo               varchar(50)       NULL,
    Telefone            varchar(20)       NULL,
    Fax                 varchar(20)       NULL,
    Celular             varchar(20)       NULL,
    Comunicacao         varchar(50)       NULL,
    Motivacao           varchar(50)       NULL,
    Orientacao          varchar(50)       NULL,
    SeqLoja             numeric(10, 0)    NULL,
    Observacao          varchar(200)      NULL,
    IndRecebeNfe        numeric(1, 0)     NULL,
    CodInstalacao       numeric(12, 0)    NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_CONTATO PRIMARY KEY (CodPessoaCliente, SeqContato)
);
CREATE TABLE IF NOT EXISTS TBT_CRITICA_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    SeqCritica              numeric(5, 0)     NOT NULL,
    Critica                 varchar(500)      NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NULL,
    CodGradeItemCarrinho    numeric(10, 0)    NULL,
    CtrlOperacao            varchar(1)        NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_CRITICA_CARRINHO PRIMARY KEY (CodCarrinho, SeqCritica)
);
CREATE TABLE IF NOT EXISTS TBT_DERIVACAO(
    CodDerivacao        varchar(20)       NOT NULL,
    Descricao           varchar(50)       NULL,
    CodSubGrade         int               NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_DERIVACAO PRIMARY KEY (CodDerivacao)
);
CREATE TABLE IF NOT EXISTS TBT_DERIVACAO_GRADE(
    CodDerivacao        varchar(20)       NOT NULL,
    CodGrade            varchar(40)       NOT NULL,
    Ordem               numeric(7, 0)     NOT NULL,
    Qtd                 int               NULL,
    IndAtivo            numeric(1, 0)     NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_DERIVACAO_GRADE PRIMARY KEY (CodDerivacao, CodGrade)
);
CREATE TABLE IF NOT EXISTS TBT_DESCONTO(
    CodDesconto           numeric(15, 0)    NOT NULL,
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoaCliente      varchar(40)       NOT NULL,
    CodGrupoCliente       varchar(10)       NULL,
    CodAtributo           varchar(200)      NULL,
    TipoAtributo          varchar(200)      NULL,
    PercentualDesconto    numeric(5, 2)     NULL,
    IDExterno             numeric(20, 0)    NULL,
    IndAtivo              numeric(1, 0)     NULL,
    Acumulador            numeric(10, 0)    NULL,
    Incidencia            varchar(1)        NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_TBT_DESCONTO PRIMARY KEY (CodDesconto)
);
CREATE TABLE IF NOT EXISTS TBT_DESCONTO_FAIXA(
    Faixa               varchar(50)       NOT NULL,
    DescontoMaximo      numeric(10, 2)    NULL,
    ValorInicial        numeric(10, 2)    NULL,
    ValorFinal          numeric(10, 2)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_DESCONTO_FAIXA PRIMARY KEY (Faixa)
);
CREATE TABLE IF NOT EXISTS TBT_ENDERECO_CLIENTE(
    CodPessoaCliente    varchar(40)       NOT NULL,
    SeqEndereco         int               NOT NULL,
    UF                  varchar(200)        NULL,
    Cidade              varchar(60)       NULL,
    Endereco            varchar(100)      NULL,
    Numero              varchar(20)       NULL,
    Complemento         varchar(100)      NULL,
    Bairro              varchar(75)       NULL,
    Telefone            varchar(20)       NULL,
    Fax                 varchar(20)       NULL,
    CEP                 varchar(30)       NULL,
    IndComercial        int               NOT NULL,
    IndResidencial      int               NOT NULL,
    IndCobranca         int               NOT NULL,
    IndEntrega          int               NOT NULL,
    IndContato          int               NOT NULL,
    IndPrincipal        int               NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    Latitude            varchar(50)       NULL,
    Longitude           varchar(50)       NULL,
    CONSTRAINT PK_TBT_ENDERECO_CLIENTE PRIMARY KEY (CodPessoaCliente, SeqEndereco)
);
CREATE TABLE IF NOT EXISTS TBT_EVENTO(
    CodEvento           varchar(20)       NOT NULL,
    NomeEvento          varchar(50)       NOT NULL,
    IndAtivo            numeric(1, 0)     NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_EVENTO PRIMARY KEY (CodEvento)
);
CREATE TABLE IF NOT EXISTS TBT_FABRICA(
    CodFabrica             varchar(20)       NOT NULL,
    Descricao              varchar(100)      NOT NULL,
    CodCondicaoEspecial    varchar(150)      NULL,
    Custom1                varchar(150)      NULL,
    Custom2                varchar(150)      NULL,
    Custom3                varchar(150)      NULL,
    Custom4                varchar(150)      NULL,
    Custom5                varchar(150)      NULL,
    IDExterno              numeric(20, 0)    NULL,
    ID                     numeric(12, 0)    NULL,
    CtrlDataOperacao       datetime          NULL, Sigla VARCHAR(30),
    CONSTRAINT PK_TBT_FABRICA PRIMARY KEY (CodFabrica)
);
CREATE TABLE IF NOT EXISTS TBT_FABRICA_SEMANAS(
    CodFabrica              varchar(20)       NOT NULL,
    CodSemana               numeric(10, 0)    NOT NULL,
    DataInicial             datetime          NOT NULL,
    DataFinal               datetime          NOT NULL,
    DataExibicao            datetime          NULL,
    QuantidadeTotal         numeric(10, 0)    NULL,
    QuantidadeDisponivel    numeric(10, 0)    NULL,
    IDExterno               numeric(20, 0)    NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_TBT_FABRICA_SEMANAS PRIMARY KEY (CodFabrica, CodSemana)
);
CREATE TABLE IF NOT EXISTS TBT_FATURAMENTO_MENSAL(
    CodCliente          varchar(40)       NOT NULL,
    CodRepresentante    varchar(31)       NOT NULL,
    AnoMes              datetime          NOT NULL,
    QtdTotal            numeric(12, 0)    NULL,
    ValorTotal          numeric(12, 2)    NULL,
    UltimaFatura        datetime          NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_FATURAMENTO_MENSAL PRIMARY KEY (CodCliente, CodRepresentante, AnoMes)
);
CREATE TABLE IF NOT EXISTS TBT_FERIADO(
    Ano                 numeric(4, 0)     NOT NULL,
    Mes                 numeric(2, 0)     NOT NULL,
    Dia                 numeric(2, 0)     NOT NULL,
    CepInicial          numeric(8, 0)     NOT NULL,
    Descricao           varchar(30)       NOT NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_FERIADO PRIMARY KEY (Ano, Mes, Dia, CepInicial)
);
CREATE TABLE IF NOT EXISTS TBT_FORMA_PAGAMENTO(
    CodFormaPagamento    varchar(20)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    ID                   numeric(12, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_TBT_FORMA_PAGAMENTO PRIMARY KEY (CodFormaPagamento)
);
CREATE TABLE IF NOT EXISTS TBT_FRETE(
    CodTipoFrete        varchar(2)        NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_FRETE PRIMARY KEY (CodTipoFrete)
);
CREATE TABLE IF NOT EXISTS TBT_GRADE(
    CodGrade            varchar(20)       NOT NULL,
    Descricao           varchar(100)      NOT NULL,
    TamanhoCaixa        int               NULL,
    IndAtivo            int               NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, QtdMultipla numeric(10,0), TipoGrade varchar(200), Padrao varchar(10),
    CONSTRAINT PK_TBT_GRADE PRIMARY KEY (CodGrade)
);
CREATE TABLE IF NOT EXISTS TBT_GRADE_ITEM_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NOT NULL,
    CodGradeItemCarrinho    numeric(10, 0)    NOT NULL,
    CodDerivacao            varchar(20)       NOT NULL,
    Qtd                     decimal(8, 0)     NOT NULL,
    CodInstalacao           numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    Excluido                int               NULL, CodProdutoSku VARCHAR(50) NULL, QtdNaGrade numeric(12,0),
    CONSTRAINT PK_TBT_GRADE_ITEM_CARRINHO PRIMARY KEY (CodCarrinho, CodItemCarrinho, CodGradeItemCarrinho)
);
CREATE TABLE IF NOT EXISTS TBT_GRADE_ITEM_PEDIDO(
    CodPedido             varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodGradeItemPedido    varchar(4)        NOT NULL,
    CodDerivacao          varchar(7)        NOT NULL,
    Qtd                   numeric(14, 5)    NULL,
    QtdFaturada           numeric(14, 5)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    Excluido              int               NULL,
	QtdEntregue           numeric(14, 5)    NULL,
	QtdCancelado           numeric(14, 5)    NULL,
	QtdAEntregar           numeric(14, 5)    NULL,
	QtdEmbalada           numeric(14, 5)    NULL, QtdDevolvido Numeric(12,0),
    CONSTRAINT PK_TBT_GRADE_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodGradeItemPedido)
);
CREATE TABLE IF NOT EXISTS TBT_GRADE_MODELO(
    CodGrade                varchar(20)       NOT NULL,
    CodModelo               varchar(20)       NOT NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_TBT_GRADE_MODELO PRIMARY KEY (CodGrade, CodModelo)
);
CREATE TABLE IF NOT EXISTS TBT_GRUPO_CLIENTE(
    CodGrupoCliente     varchar(30)       NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    Desconto            numeric(5, 2)     NULL,
    IDExterno           numeric(20, 0)    NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    DescricaoGrupo      varchar(150)      NULL,
    CONSTRAINT PK_TBT_GRUPO_CLIENTE PRIMARY KEY (CodGrupoCliente)
);
CREATE TABLE IF NOT EXISTS TBT_HISTORICO_VENDA(
    Filial              varchar(50)       NOT NULL,
    NumeroVenda         varchar(40)       NOT NULL,
    DataVenda           datetime          NOT NULL,
    CodCliente          varchar(40)       NOT NULL,
    CodRepresentante    varchar(31)       NOT NULL,
    TotalVenda          numeric(12, 2)    NOT NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_HISTORICO_VENDA PRIMARY KEY (Filial, NumeroVenda, DataVenda, CodCliente)
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
	DataEntrega		        datetime          NULL,
    CodDeposito             varchar(20)       NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(4, 0)     NULL,
    QtdTotal                numeric(8, 0)     NULL,
    ValorUnitario           numeric(12, 2)    NULL,
    ValorUnitarioLiquido    numeric(12, 2)    NULL,
    PercDesc                numeric(12, 2)    NULL,
    PercDesc1               numeric(12, 2)    NULL,
    PercDesc2               numeric(12, 2)    NULL,
    PercDesc3               numeric(12, 2)    NULL,
    PercDesc4               numeric(12, 2)    NULL,
    CodInstalacao           numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    Excluido                int               NULL, CodKit varchar(200), CodItemProntaEntrega varchar(200), CodTabelaPreco varchar(200), DataEstoque DateTime, Tipo varchar(200), QtdNaCaixa numeric(10,0), TipoGradeIncluida varchar(200), UsaDescontoItem INT, Comissao Numeric(10,2), FatorKit NUMERIC(10,0), PedidoMae VARCHAR(50), CoeficienteUf Numeric(10,2), CoeficienteSegmento Numeric(10,2), CoeficientePrazo Numeric(10,2), QtdDisponivel INT, DataAlocacao DateTime, CodCarrinhoOriginal VARCHAR(50), QtdDistribuida INT, IndEstoqueValidado INT, DescontoKit NUMERIC(10,2), AcrescimoKit NUMERIC(10,2), CodCarrinhoAlocado VARCHAR(50), StatusFilho VARCHAR(50), NotaFilho VARCHAR(50), CodCarrinhoDestino VARCHAR(50), DataEmissaoOriginal DATETIME, DataEntregaOriginal DATETIME, DataEstoqueOriginal DATETIME, QtdTotalOriginal NUMERIC(8,0), StatusEstoque VARCHAR(100), DataDisponibilidade VARCHAR(50), PercDesc5 NUMERIC(12,2), ValorUnitarioLiquidoOriginal NUMERIC(17,2), ValorUnitarioLiquidoDif NUMERIC(17,2), Markup NUMERIC(10,4), IsAplicaMarkup INT, Localizacao VARCHAR(50), Estabelecimento VARCHAR(50), NomeLoja VARCHAR(100), Agrupador VARCHAR(60), ItemSemGrade INT,
    CONSTRAINT PK_TBT_ITEM_CARRINHO PRIMARY KEY (CodCarrinho, CodItemCarrinho)
);
CREATE TABLE IF NOT EXISTS "TBT_ITEM_PEDIDO_TMP"(
    CodPedido               varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    CodColecao              varchar(20)       NULL,
    CodLancamento           varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    QtdTotal                numeric(38, 5)    NULL,
    QtdFaturada             numeric(38, 5)    NULL,
    ValorUnitario           numeric(15, 2)    NULL,
    ValorUnitarioLiquido    numeric(15, 2)    NULL,
    ValorTotal              numeric(38, 6)    NULL,
    CodEmpresa              varchar(4)        NULL,
    CodFilial               varchar(4)        NULL,
    SerieNF                 varchar(6)        NULL,
    NumeroNF                varchar(15)        NULL,
    PercentualDesconto      numeric(5, 2)     NULL,
    PerDs1                  numeric(5, 2)     NULL,
    PerDs2                  numeric(5, 2)     NULL,
    PerDs3                  numeric(5, 2)     NULL,
    PerDs4                  numeric(5, 2)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    UnidadeMedida           varchar(20)       NULL,
    Cor                     varchar(10)       NULL,
    AnoPedido               varchar(5)        NULL,
    ValorAlterado           varchar(2)        NULL,
    CodClassificacaoItem    varchar(10)       NULL,
    Excluido                int               NULL, FatorKit NUMERIC(10,0), Codkit VARCHAR(200), QtdSolicitada numeric(10,0), QtdDisponivel numeric(10,0),
    CONSTRAINT PK_TBT_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido)
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_PRONTA_ENTREGA(
    CodItemProntaEntrega    varchar(50)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    Quantidade              numeric(38, 5)    NULL,
    CodDeposito             varchar(20)       NULL,
    CodFabrica              varchar(20)       NULL,
    DataDisponibilidade     datetime          NULL,
    Estabelecimento         varchar(150)      NULL,
    Agrupador               varchar(150)      NULL,
    IDExterno               numeric(10, 0)    NULL,
    ID                      numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL, CodBarra VARCHAR(100) NULL, Cor   varchar(200), Site   varchar(200), Configuracao   varchar(200), Localizacao   varchar(200), NumeroItem   varchar(200), QuantidadeEstoqueFuturo   NUMERIC(38,5), QtdOriginal NUMERIC(38,0), IndEstoqueFuturo INT,
    CONSTRAINT PK_TBT_ITEM_PRONTA_ENTREGA PRIMARY KEY (CodItemProntaEntrega)
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_TABELA_PRECO(
    CodTabelaPreco      varchar(10)       NOT NULL,
    CodProduto          varchar(100)      NOT NULL,
    PercentualComissao  numeric(10, 4)    NULL,
	Markup              numeric(10, 4)    NULL,
	Preco               numeric(10, 4)    NULL,
    PrecoSugestao       numeric(10, 4)    NULL,
    IndPromocional      numeric(1, 0)     NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, PrecoOriginal NUMERIC(17,2), PrecoPVL NUMERIC(17,2), DataPrecoFim DATETIME, HabilitaVenda VARCHAR(5), HabilitaVendaPE VARCHAR(5), DataEntregaInicial DATETIME, DataEntregaFinal DATETIME, Desconto NUMERIC(12,2),
    CONSTRAINT PK_TBT_ITEM_TABELA_PRECO PRIMARY KEY (CodTabelaPreco, CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_MARCA(
    CodMarca            varchar(15)       NOT NULL,
    Descricao           varchar(30)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, CorPrimaria  VARCHAR(50), CorDestaque  VARCHAR(50), CorButtonNiveis  VARCHAR(50), CorFontButtonNiveis  VARCHAR(50), CodTabelaPreco  VARCHAR(100), ConsultaSoComAtendimento  INTEGER, PercentualDescontoPermitido  VARCHAR(100),
    CONSTRAINT PK_TBT_MARCA PRIMARY KEY (CodMarca)
);
CREATE TABLE IF NOT EXISTS TBT_MARCA_CLIENTE(
    CodMarca                  varchar(15)       NOT NULL,
    CodPessoaCliente          varchar(40)       NOT NULL,
    CodPessoaRepresentante    varchar(40)       NOT NULL,
    CodPessoaVendedor         varchar(40)       NULL,
    CodPessoaVendedorSeg      varchar(40)       NULL,
    CodTabelaPreco            varchar(10)       NULL,
    CodCondicaoPagamento      varchar(100)      NULL,
    CodFormaPagamento         varchar(30)       NULL,
    CodListaPreco             varchar(5)        NULL,
    CodTransportadora         varchar(30)       NULL,
    CodRedespacho             varchar(30)       NULL,
    IndBloqueioPedido         int               NOT NULL,
    TnsPedido                 varchar(5)        NULL,
    AcePar                    varchar(1)        NULL,
    Custom1                   int               NULL,
    Custom2                   int               NULL,
    Custom3                   int               NULL,
    ID                        numeric(12, 0)    NULL,
    CtrlDataOperacao          datetime          NULL, CodPessoaGerente VARCHAR(40) NULL,
    CONSTRAINT PK_TBT_MARCA_CLIENTE PRIMARY KEY (CodMarca, CodPessoaCliente, CodPessoaRepresentante)
);
CREATE TABLE IF NOT EXISTS TBT_MARKETING(
    CodMarketing        numeric(8, 0)     NOT NULL,
    CodTipoMarketing    decimal(2, 0)     NOT NULL,
    CodMarca            varchar(15)       NULL,
    Titulo              varchar(100)      NULL,
    Descricao           varchar(200)      NULL,
    TipoArquivo         varchar(3)        NULL,
    NomeArquivo         varchar(255)      NULL,
    CodColecao          varchar(10)       NULL,
    IndAtivo            int               NOT NULL,
    IndDestaque         int               NOT NULL,
    Publicacao          datetime          NULL,
    ImagemArquivo       blob              NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_MARKETING PRIMARY KEY (CodMarketing)
);
CREATE TABLE IF NOT EXISTS TBT_MARKETING_MODELO(
    CodMarketing        numeric(8, 0)     NOT NULL,
    CodMarca            varchar(15)       NOT NULL,
    CodModelo           varchar(20)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_MARKETING_MODELO PRIMARY KEY (CodMarketing, CodMarca, CodModelo)
);
CREATE TABLE IF NOT EXISTS TBT_META(
    CodMeta               varchar(50)       NOT NULL,
    CodRepresentante      varchar(200)      NULL,
	Descricao			  varchar(200)      NULL,
	Meta				  numeric(14,4)     NULL,
	Realizado		      numeric(14,4)     NULL,
	IndAtivo		      numeric(10,0)     NULL,
    VigenciaInicial       datetime          NULL,
    VigenciaFinal         datetime          NULL,
    CtrlDataOperacao      datetime          NULL,
    ID                    numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_META PRIMARY KEY (CodMeta)
);
CREATE TABLE IF NOT EXISTS TBT_MODELO(
    CodMarca               varchar(15)       NOT NULL,
    CodModelo              varchar(20)       NOT NULL,
    Descricao              varchar(200)      NULL,
    CodProdutoFoto         varchar(100)      NULL,
    Ranking                int               NULL,
    IndMidia               int               NULL,
    CodFilial              varchar(4)        NULL,
    DataVigenciaInicial    datetime          NULL,
    DataVigenciaFinal      datetime          NULL,
    DataEntregaInicial     datetime          NULL,
    DataEntregaFinal       datetime          NULL,
    Empresa                varchar(20)       NULL,
    CodigoBarra            varchar(50)       NULL,
    CodGrade               varchar(20)       NULL,
    ID                     numeric(12, 0)    NULL,
    CtrlDataOperacao       datetime          NULL, TamanhosPossiveis VARCHAR(100), CodLinha VARCHAR(10),
    CONSTRAINT PK_TBT_MODELO PRIMARY KEY (CodMarca,  CodModelo)
);
CREATE TABLE IF NOT EXISTS TBT_MUNICIPIO(
    CodMunicipio        numeric(10, 0)    NOT NULL,
    NomeMunicipio       varchar(100)      NOT NULL,
    Uf                  varchar(2)        NOT NULL,
    IndCapital          numeric(1, 0)     NOT NULL,
    Populacao           numeric(10, 0)    NULL,
    Classificacao       varchar(1)        NULL,
    IPC                 numeric(15, 5)    NULL,
    IDExterno           numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, MinimoFobClienteNovo numeric(12,4), MinimoFob numeric(12,4), MinimoCIF numeric(12,4), ParcelaMinima numeric(12,4),
    CONSTRAINT PK_TBT_MUNICIPIO PRIMARY KEY (CodMunicipio)
);
CREATE TABLE IF NOT EXISTS TBT_NOTA_FISCAL(
    CodEmpresa               varchar(20)       NOT NULL,
    NumeroNF                 varchar(16)       NOT NULL,
    SerieNF                  varchar(10)       NOT NULL,
    CodNotaFiscal            numeric(12, 0)    NULL,
    CodPessoaCliente         varchar(40)       NOT NULL,
    DataEmissao              datetime          NOT NULL,
    DataEntrega              datetime          NULL,
    CodSituacaoNotaFiscal    numeric(8, 0)     NOT NULL,
    QtdTotal                 numeric(14, 5)    NULL,
    ValorTotal               numeric(15, 2)    NULL,
    CodFilial                varchar(4)        NOT NULL,
    Custom1                  varchar(150)      NULL,
    Custom2                  varchar(150)      NULL,
    Custom3                  varchar(150)      NULL,
    Custom4                  varchar(150)      NULL,
    Custom5                  varchar(150)      NULL,
    ID                       numeric(10, 0)    NULL,
    CtrlDataOperacao         datetime          NULL,
    CONSTRAINT PK_TBT_NOTA_FISCAL PRIMARY KEY (CodEmpresa, NumeroNF, SerieNF)
);
CREATE TABLE IF NOT EXISTS TBT_OBSERVACAO_ITEM_PEDIDO(
    CodPedido           varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodObservacao       varchar(10)       NOT NULL,
    Observacao          varchar(75)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_OBSERVACAO_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodObservacao)
);
CREATE TABLE IF NOT EXISTS TBT_PARAMETRO(
    CodParametro        varchar(20)       NOT NULL,
    Valor               varchar(100)      NOT NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_PARAMETRO PRIMARY KEY (CodParametro)
);
CREATE TABLE IF NOT EXISTS TBT_PEDIDO(
    CodPedido                      varchar(30)       NOT NULL,
    CodCarrinho                    varchar(30)       NULL,
    CodMarca                       varchar(15)       NULL,
    CodPessoaCliente               varchar(40)       NOT NULL,
    CodPessoaRepresentante         varchar(40)       NOT NULL,
    CodPessoaPreposto              varchar(40)       NULL,
    CodSituacaoPedido              varchar(30)       NOT NULL,
    CodTipoPedido                  varchar(30)       NOT NULL,
    CodUsuario                     numeric(8, 0)     NULL,
    CodTabelaPreco                 varchar(20)       NULL,
    CodTabelaPrecoPVL              varchar(20)       NULL,
    CodCondicaoPagamento           varchar(100)      NULL,
    CodAtendimento                 varchar(30)       NULL,
    CodGrupoProduto                varchar(20)       NULL,
    CodPromocao                    varchar(20)       NULL,
    DataEmissao                    datetime          NULL,
    DataEntrega                    datetime          NULL,
    QtdTotal                       int               NULL,
    ValorTotal                     numeric(20, 4)    NULL,
    OrdemCompra                    varchar(50)       NULL,
    Observacoes                    varchar(500)      NULL,
    CodLinha                       varchar(30)       NULL,
    PercentualComissaoRep          numeric(20, 4)    NULL,
    Email                          varchar(100)      NULL,
    CodFilial                      varchar(30)       NULL,
    CodCategoriaCliente            varchar(30)       NULL,
    CodFormaPagamento              varchar(20)       NULL,
    CodListaPreco                  varchar(5)        NULL,
    CodTransportadora              varchar(30)       NULL,
    CodRedespacho                  varchar(30)       NULL,
    TnsPedido                      varchar(5)        NULL,
    AcePar                         varchar(1)        NULL,
    IndFaturamentoAntecipado       int               NULL,
    CodInstalacao                  int               NULL,
    NumeroNF                       varchar(30)       NULL,
    DiasBonificacao                numeric(10, 0)    NULL,
    AceitaFaturamentoAntecipado    numeric(1, 0)     NULL,
    CodSemana                      varchar(20)       NULL,
    DataCadastro                   datetime          NULL,
    ID                             numeric(12, 0)    NULL,
    CtrlDataOperacao               datetime          NULL,
    PercentualDesconto             numeric(5, 0)     NULL,
    CodPedidoRepresentante         varchar(20)       NULL,
    CodEvento                      varchar(20)       NULL,
    CodTipoFrete                   varchar(2)        NULL, PedidoMae VARCHAR(50), IndPedidoMae INT,
    CONSTRAINT PK_TBT_PEDIDO PRIMARY KEY (CodPedido)
);
CREATE TABLE IF NOT EXISTS TBT_PESSOA(
    CodPessoa               varchar(40)       NOT NULL,
    Nome                    varchar(250)      NULL,
    CodTipoPessoa           varchar(1)        NOT NULL,
	CNPJ                    varchar(20)		  NULL,
    CodCondicaoPagamento    varchar(100)      NULL,
    PercentualDesconto      decimal(5, 2)     NULL,
	PercentualComissaoBase  decimal(5, 2)     NULL,
    IndAtivo                int               NOT NULL,
    Comissao                numeric(5, 2)     NULL,
    Email                   varchar(200)      NULL,
    CodPessoaERP            varchar(31)       NULL,
    CodPessoaAFV            varchar(31)       NULL,
    Custom1                 varchar(150)      NULL,
    Custom2                 varchar(150)      NULL,
    CodTabelaPreco          varchar(10)       NULL,
    CodPessoaTransportadora varchar(40)       NULL,
    CodPessoaRedespacho     varchar(40)       NULL,
    Telefone1               varchar(20)       NULL,
    ID                      numeric(13, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_TBT_PESSOA PRIMARY KEY (CodPessoa)
);
CREATE TABLE IF NOT EXISTS TBT_PRAZO_ADICIONAL(
    CodTipoPedido              varchar(30)       NOT NULL,
    DiasPrazoAdicional         numeric(10, 0)    NOT NULL,
    DiasIni                    numeric(4, 0)     NOT NULL,
    DiasFim                    numeric(4, 0)     NOT NULL,
    Percentual                 numeric(5, 2)     NOT NULL,
    IndAtivo                   numeric(1, 0)     NOT NULL,
    AbatimentoComissao         numeric(5, 2)     NULL,
    IncidenciaRepresentante    numeric(5, 0)     NULL,
    IncidenciaCliente          numeric(5, 0)     NULL,
    IncidenciaGrupo            numeric(5, 0)     NULL,
    IDExterno                  numeric(10, 0)    NULL,
    ID                         numeric(12, 0)    NULL,
    CtrlDataOperacao           datetime          NULL,
    CONSTRAINT PK_TBT_PRAZO_ADICIONAL PRIMARY KEY (CodTipoPedido, DiasPrazoAdicional)
);
CREATE TABLE IF NOT EXISTS TBT_PRAZO_CLIENTE(
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoaCliente      varchar(40)       NOT NULL,
    DiasPrazoAdicional    numeric(10, 0)    NOT NULL,
    IDExterno             numeric(10, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_TBT_PRAZO_CLIENTE PRIMARY KEY (CodTipoPedido, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_PRAZO_REPRESENTANTE(
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoa             varchar(40)       NOT NULL,
    DiasPrazoAdicional    numeric(10, 0)    NOT NULL,
    IDExterno             numeric(10, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_TBT_PRAZO_REPRESENTANTE PRIMARY KEY (CodTipoPedido, CodPessoa)
);
CREATE TABLE IF NOT EXISTS TBT_PRODUTO(
    CodProduto                 varchar(100)      NOT NULL,
    CodMarca                   varchar(15)       NOT NULL,
    CodModelo                  varchar(20)       NOT NULL,
    Descricao                  varchar(200)      NULL,
    DescricaoCompleta          varchar(8000)      NULL,
    DescricaoMaterial          varchar(200)      NULL,
    DescricaoCor               varchar(200)      NULL,
	Situacao                   varchar(200)      NULL,
    VendaBloqueada             int               NOT NULL,
    DisponivelRepresentante    numeric(1, 0)     NULL,
	CodBarra                   varchar(13)       NULL,
    Ranking                    int               NULL,
    PrecoVenda                 numeric(10, 2)    NULL,
	CodProdutoFoto             varchar(100)      NULL,
	IndProntaEntrega           int               NOT NULL,
    IndPromocional             numeric(1, 0)     NULL,
    IndNovidade                numeric(1, 0)     NULL,
    DataFinalNovidade          datetime          NULL,
    PossuiFoto                 int               NOT NULL,
    IndMidia                   int               NOT NULL,
    Dimensoes                  varchar(100)      NULL,
    Peso                       numeric(10, 2)    NULL,
    CodGrade                   varchar(20)       NULL,
    Custom1                    nchar(150)        NULL,
    Custom2                    varchar(150)      NULL,
    Custom3                    varchar(150)      NULL,
    TamanhoInicial             varchar(20)       NULL,
    TamanhoFinal               varchar(20)       NULL,
    UnidadeMedida              varchar(20)       NULL,
    Acabamento                 varchar(40)       NULL,
    TipoAcabamento             varchar(50)       NULL,
	DataInicioVendas           datetime          NULL,
	DataFimVendas              datetime          NULL,
	Composicao                 varchar(400)       NULL,
	EAN                        varchar(100)       NULL,
	Novo                       varchar(100)       NULL,
	ID                         bigint            NULL,
    CtrlDataOperacao           datetime          NULL, Html BLOB, IndKit int, QtdMultipla numeric(12,0), QtdMultiplaEncaixotamento varchar(100), Cor varchar(100), CodProdutoRelacionado varchar(100), ComposicaoCabedal varchar(400), ComposicaoSolado varchar(400), DescricaoReduzida varchar(200), Tipo varchar(200), IndPrivateLabel INT, IndTamanhoGrande INT, Familia VARCHAR(50), RestricaoLocal VARCHAR(10), DataMinima DATETIME, ExibirSemSaldo INT, IndCampeaoVenda INT, IDProduto INT, IDModelo INT, IDLinha INT, IDSubCategoria INT, IDCategoria INT, IndEstoqueAvulso INT, IndMidiaAux INT, IndRecomendacao INT,
    CONSTRAINT PK_TBT_PRODUTO PRIMARY KEY (CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_SITUACAO_CLIENTE(
    CodSituacaoCliente    varchar(10)       NOT NULL,
    Descricao             varchar(50)       NOT NULL,
    IDExterno             numeric(20, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_TBT_SITUACAO_CLIENTE PRIMARY KEY (CodSituacaoCliente)
);
CREATE TABLE IF NOT EXISTS TBT_SITUACAO_PEDIDO(
    CodSituacaoPedido    varchar(30)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    OrdemExibicao        numeric(2, 0)     NULL,
    ID                   numeric(12, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_TBT_SITUACAO_PEDIDO PRIMARY KEY (CodSituacaoPedido)
);
CREATE TABLE IF NOT EXISTS TBT_SITUACAO_TITULO(
    CodSituacaoTitulo    varchar(40)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    ID                   numeric(10, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_TBT_SITUACAO_TITULO PRIMARY KEY (CodSituacaoTitulo)
);
CREATE TABLE IF NOT EXISTS TBT_TABELA_PRECO(
    CodTabelaPreco      varchar(10)       NOT NULL,
    Moeda               varchar(10)       NOT NULL,
    Descricao           varchar(45)       NOT NULL,
    Tipo                varchar(100)      NULL,
    IndAtivo            int               NOT NULL,
    FinalVigencia       datetime          NULL,
    InicioVigencia      datetime          NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_TABELA_PRECO PRIMARY KEY (CodTabelaPreco)
);
CREATE TABLE IF NOT EXISTS TBT_TABELA_PRECO_INDICE(
    CodTabelaPreco      varchar(10)       NOT NULL,
	Markup              numeric(10, 4)    NOT NULL,
	PercentualComissao  numeric(10, 4)    NULL,
	IndAtivo            int               NOT NULL,
    VigenciaInicial     datetime          NULL,
    VigenciaFinal       datetime          NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_TABELA_PRECO PRIMARY KEY (CodTabelaPreco,Markup)
);
CREATE TABLE IF NOT EXISTS TBT_TIPO_MARKETING(
    CodTipoMarketing    decimal(2, 0)     NOT NULL,
    Descricao           varchar(200)      NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_TIPO_MARKETING PRIMARY KEY (CodTipoMarketing)
);
CREATE TABLE IF NOT EXISTS TBT_TIPO_PEDIDO(
    CodTipoPedido       varchar(30)       NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, ValorMinimo NUMERIC(10,2), TipoPedido VARCHAR(10), IndValidaPrazo INT,
    CONSTRAINT PK_TBT_TIPO_PEDIDO PRIMARY KEY (CodTipoPedido)
);
CREATE TABLE IF NOT EXISTS TBT_TIPO_PESSOA(
    CodTipoPessoa       varchar(1)     NOT NULL,
    Descricao           varchar(20)    NOT NULL,
    ID                  int            NULL,
    CtrlDataOperacao    datetime       NULL,
    CONSTRAINT PK_TBT_TIPO_PESSOA PRIMARY KEY (CodTipoPessoa)
);
CREATE TABLE IF NOT EXISTS TBT_TITULO(
	[CodEmpresa] [varchar](4) NOT NULL,
	[CodFilial] [varchar](4) NOT NULL,
	[NumeroTitulo] [varchar](30) NOT NULL,
	[CodPessoaCliente] [varchar](40) NOT NULL,
	[CodSituacaoTitulo] [varchar](40) NOT NULL,
	[CodPessoaRepresentante] [varchar](40) NULL,
	[NumeroTituloBanco] [varchar](20) NULL,
	[Tipo] [varchar](3) NOT NULL,
	[CodPortador] [varchar](30) NULL,
	[DataVencimento] [datetime] NULL,
	[DataPagamento] [datetime] NULL,
	[ValorAberto] [numeric](15, 2) NULL,
	[ValorTotal] [numeric](15, 2) NULL,
	[ValorPago] [numeric](15, 2) NULL,
	[DataEmissao] [datetime] NULL,
	[CodFilialNF] [varchar](4) NOT NULL,
	[NumeroNF] [varchar](20) NOT NULL,
	[SerieNF] [varchar](3) NULL,
	[ID] [numeric](10, 0)  NOT NULL,
	[CtrlDataOperacao] [datetime] NULL,
    CONSTRAINT PK_TBT_TITULO PRIMARY KEY (CodEmpresa, CodFilial, NumeroTitulo)
);
CREATE TABLE IF NOT EXISTS TBT_TRANSPORTADORA_REP(
    CodTransportadoraRep       varchar(40)       NOT NULL,
    CodFabrica                 varchar(20)       NOT NULL,
    CodPessoaRepresentante     varchar(40)       NOT NULL,
    CodPessoaTransportadora    varchar(40)       NOT NULL,
    CodMunicipio               numeric(10, 0)    NULL,
    CodPortador                varchar(10)       NULL,
    UF                         varchar(2)        NULL,
    CtrlDataOperacao           datetime          NULL,
    ID                         numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_TRANSPORTADORA_REP PRIMARY KEY (CodTransportadoraRep)
);
CREATE TABLE IF NOT EXISTS TBT_UF(
    Uf                  varchar(2)        NOT NULL,
    Descricao           varchar(40)       NULL,
    ValorMinimo         numeric(10, 2)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, PercentualDesconto Numeric(10,2),
    CONSTRAINT PK_TBT_UF PRIMARY KEY (Uf)
);
CREATE TABLE IF NOT EXISTS TBT_USUARIO(
    CodUsuario          numeric(10, 0)    NULL,
    CodPessoa           varchar(40)       NOT NULL,
    Login               varchar(30)       NULL,
    Senha               varchar(20)       NULL,
    IndAtivo            int               NOT NULL,
    CodTabelaPreco      varchar(30)       NULL,
    CodMarca            varchar(15)       NULL,
    TipoMercado         varchar(1)        NULL,
    FazPedidoIpad       numeric(1, 0)     NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, SenhaCripto VARCHAR(50), PermiteForcarImplantacao INT,
    CONSTRAINT PK_TBT_USUARIO PRIMARY KEY (CodUsuario)
);
CREATE TABLE IF NOT EXISTS TBT_USUARIO_CLIENTE(
    CodUsuario          numeric(10, 0)    NOT NULL,
    CodPessoaCliente    varchar(40)       NOT NULL,
    CONSTRAINT PK_TBT_USUARIO_CLIENTE PRIMARY KEY (CodUsuario, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_FOTO_PRODUTO(
    CodProdutoFoto  VARCHAR(20)  NOT NULL,
    CodProduto      VARCHAR(20) NULL,
	CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
	IDExterno       VARCHAR(20) NULL,
    Imagem          BLOB,
    ID              INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS TBT_FOTO_PRODUTO_MINI(
    CodProdutoFoto        VARCHAR(20)  NOT NULL,
    CodProduto            VARCHAR(20) NULL,
    CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	IDExterno       VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem                BLOB,
    ID                    INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS TBT_FOTO_PRODUTO_EXTRA(
    CodProdutoFoto    VARCHAR(20) NOT NULL,
    CodProduto        VARCHAR(20) NULL,
    CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	IDExterno       VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem            BLOB,
    ID                INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS TBT_FOTO_MARCA (
    CodFotoMarca VARCHAR(20) PRIMARY KEY  NOT NULL ,
    CodMarca VARCHAR(8),
    CodFoto VARCHAR(100),
	CtrlOperacao     VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem BLOB,
    ID INTEGER
);
CREATE TABLE IF NOT EXISTS TBT_CLIENTE_CONDICAO_PAGAMENTO
(
    CodCondicaoPagamento     varchar(200)       NOT NULL,
    CodPessoaCliente    varchar(200)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_CLIENTE_CONDICAO_PAGAMENTO PRIMARY KEY (CodCondicaoPagamento, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_CALCULO_PRECO
(
    Chave  varchar(200) NOT NULL,
    Marca varchar(200) NOT NULL,
	Origem varchar(200) NOT NULL,
	UFOrigem varchar(200) NOT NULL,
	UFDestino varchar(200) NOT NULL,
	Desconto numeric(12, 4) NOT NULL,
	ICMS numeric(12, 4) NOT NULL,
    CtrlDataOperacao DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_TBT_CALCULO_PRECO PRIMARY KEY (ID)
 );
CREATE TABLE IF NOT EXISTS TBT_PRODUTO_GRADE
(
    CodProduto  varchar(200) NOT NULL,
    CodGrade varchar(200) NOT NULL,
	Tamanhos varchar(200) NOT NULL,
    CtrlDataOperacao DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_TBT_PRODUTO_GRADE PRIMARY KEY (CodProduto, CodGrade)
 );
CREATE TABLE IF NOT EXISTS TBT_NIVEL(
    CodNivel            varchar(18)     NOT NULL,
	Ordem				int				NOT NULL,
    Titulo              varchar(200)    NULL,
	Descricao           varchar(200)    NULL,
	FiltroCatalogo		int				NULL,
	QuebraPedido    	int				NULL,
	ValidaMultiplos  	int				NULL,
	ExibirNoDetalhe		int				NULL,
	PermiteSelecaoMultipla	int				NULL,
	SegmentaCliente		int				NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL, IndTecnologia bit NULL, DefineDesconto int null, DefinePreco int null, RecarregaCatalogo int null, IndDetalheMaterial bit NULL, FiltroCatalogoSortido varchar(100) null, IndGeraCatalogo varchar(100) null, IndObrigatorioGeraCatalogo varchar(100) null, IndPermiteMultiploGeraCatalogo varchar(100) null, OrdemGeraCatalogo numeric(10,0), OrdemPE INT,
    CONSTRAINT PK_TBT_NIVEL PRIMARY KEY (CodNivel)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_ATRIBUTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Descricao           varchar(200)    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_QUANTIDADE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Quantidade          numeric(15,0)   NULL,
    IndAtivo		    int			    NULL,
	IndQtdMultipla      int			    NULL,
	IndQtdMinima        int			    NULL,
	IndValidaPorItem    int			    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_COTA(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Quantidade          numeric(15,0)   NULL,
    DataInicial		    DateTime	    NULL,
	DataFinal		    DateTime	    NULL,
	DataInicialVenda    DateTime	    NULL,
	DataFinalVenda	    DateTime	    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_GRADE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodGrade			varchar(200)	NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_GRADE PRIMARY KEY (CodNivel,CodAtributo,CodGrade)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_PRODUTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodProduto			varchar(200)	NOT NULL,
	IndAtivo             int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_PRODUTO PRIMARY KEY (CodNivel,CodAtributo,CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_PESSOA_NIVEL(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoa			varchar(200)	NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_PRODUTO PRIMARY KEY (CodNivel,CodAtributo,CodPessoa)
);
CREATE TABLE IF NOT EXISTS TBT_GERENTE_VENDEDOR(
    CodPessoaGerente       varchar(40)  NOT NULL,
	CodPessoaRepresentante varchar(40)  NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_GERENTE_VENDEDOR PRIMARY KEY (CodPessoaGerente,CodPessoaRepresentante)
);
CREATE TABLE IF NOT EXISTS TBT_PESSOA_TABELA_PRECO(
    CodPessoa           varchar(200)      NOT NULL,
	CodTabelaPreco      varchar(200)      NOT NULL,
	IndAtivo            numeric(12, 4)    NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_PESSOA_TABELA_PRECO PRIMARY KEY (CodPessoa, CodTabelaPreco)
);
CREATE TABLE IF NOT EXISTS TBT_PRAZO(
    DiasPrazoMedio	  varchar(200)       NOT NULL,
	Descricao     varchar(200)       NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, CoeficientePrazo NUMERIC(10,3), Dias VARCHAR(3),
    CONSTRAINT PK_TBT_PRAZO PRIMARY KEY (DiasPrazoMedio)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_CLIENTE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoaCliente	varchar(200)	NOT NULL,
	IndAtivo            int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_CLIENTE PRIMARY KEY (CodNivel,CodAtributo,CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_ATENDIMENTO ( 
    CodAtendimento VARCHAR(20) PRIMARY KEY NOT NULL, 
    CodInstalacao VARCHAR(20) NOT NULL,
	CodMarca VARCHAR(8) NOT NULL, 
    CodUsuario NUMERIC(8, 0) NOT NULL, 
    Descricao VARCHAR(50), 
    CodEvento VARCHAR(10), 
    TipoClienteAtendimento VARCHAR(1) NULL,
    IndAberto INTEGER NOT NULL DEFAULT (1), 
    CodTabelaPreco varchar(10) NULL,
    CodCondicaoPagamento VARCHAR(20) NULL,
    CodTransportadora VARCHAR(31) NULL,
    TipoFrete		  VARCHAR(3) NULL,
    PrazoMedio		  Numeric(3,0) NULL,
	PrazoAdicional    Numeric(3,0) NULL,
    PedidoBonificado  VARCHAR(20) NULL,
    CtrlDataOperacao  DATETIME, 
    ID NUMERIC(12, 0)
    , PercentualDesconto1 NUMERIC(10,2), IndPrivateLabel INT);
CREATE TABLE IF NOT EXISTS SYNC_ATENDIMENTO_CLIENTE
(
    CodAtendimento varchar(20) NOT NULL,
    CodPessoaCliente varchar(20) NOT NULL,
    Apelido varchar(100),
    PRIMARY KEY (CodAtendimento, CodPessoaCliente)
 );
CREATE TABLE IF NOT EXISTS SYNC_ITEM_ATENDIMENTO(
   CodAtendimento varchar(20) NOT NULL,
   CodProduto varchar(100) NOT NULL,
   CtrlDataOperacao datetime NULL,
   PRIMARY KEY(CodAtendimento, CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_CARRINHO_NIVEL(
    CodCarrinho                    varchar(20)       NOT NULL,
    CodNivel                       varchar(20)       NOT NULL,
	CodAtributo                    varchar(200)      NOT NULL,
    CONSTRAINT PK_SYNC_CARRINHO_NIVEL PRIMARY KEY (CodCarrinho,CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS SYNC_CARRINHO(
    CodCarrinho                    varchar(20)       NOT NULL,
    CodMarca                       varchar(8)        NOT NULL,
    CodPessoaCliente               varchar(20)       NOT NULL,
    CodPessoaRepresentante         varchar(20)       NULL,
    CodPessoaPreposto              varchar(20)       NULL,
    CodSituacaoPedido              varchar(20)       NOT NULL,
    CodTipoPedido                  varchar(20)       NULL,
    CodUsuario                     numeric(8, 0)     NOT NULL,
    CodCondicaoPagamento           varchar(100)      NULL,
	CodTabelaPreco                 varchar(100)      NULL,
    CodAtendimento                 varchar(20)       NULL,
    DataEmissao                    datetime          NULL,
    DataEntrega                    datetime          NULL,
    QtdTotal                       int               NULL,
    ValorTotal                     numeric(17, 2)    NULL,
    OrdemCompra                    varchar(30)       NULL,
    Observacoes                    varchar(1000)     NULL,
    CodPedido                      varchar(20)       NULL,
    AceitaFaturamentoAntecipado    varchar(1)        NULL,
    CifFob                         varchar(1)        NULL,
	CodDeposito                    varchar(20)       NULL,
    CodPedidoOrigem                varchar(20)       NULL,
    CodInstalacao                  varchar(20)       NULL,
    PercentualDesconto             numeric(5, 2)     NULL,
	PercentualDesconto1            numeric(5, 2)     NULL,
	PercentualDesconto2            numeric(5, 2)     NULL,
	PercentualDesconto3            numeric(5, 2)     NULL,
    ValorTotalLiquido              numeric(17, 2)    NULL,
	PrazoMedio                     numeric(3, 0)     NULL,
	PrazoAdicional                 numeric(3, 0)     NULL,
    PedidoBonificado               varchar(20)       NULL,
	IndNecessitaAprovacao          varchar(20)       NULL,
	AceitaAdicionalFrete           varchar(20)       NULL,
	CtrlDataOperacao               datetime          NULL,
    ID                             numeric(12, 0)    NOT NULL, IndBloqueado numeric(10, 0), CupomChave varchar(50) NULL, CodPedidoDestino varchar(20) NULL, PercentualComissaoRep  NUMERIC(17,2), PercentualComissaoRep2 NUMERIC(17,2), Observacoes1 VARCHAR(1000), IndPrivateLabel INT, IndPedidoMae INT, PedidoMae VARCHAR(50), AceitaFaturamentoParcial VARCHAR(1), IndEmAlocacao INT, CodPoliticaComercial varchar(20) NULL, MotivoCancelamento VARCHAR(1000), JustificativaDesconto VARCHAR(1000), JustificativaDescGer VARCHAR(1000), CodAgrupamentoLinha INT, CodPaisGrade VARCHAR(10), CodLinha VARCHAR(20), CodSemana VARCHAR(10), CodFabrica VARCHAR(10), CodCondicaoEspecial VARCHAR(50), IndPrecoLiquido INT, CodGrupoCliente VARCHAR(30), IsAplicaMarkup INT, Markup NUMERIC(10,4), DiasBonificacao VARCHAR(10), DiasFatAntecipado VARCHAR(10), PercentualDesconto4 numeric(10,4), PercentualDesconto5 numeric(10,4), CodTransportadora VARCHAR(200), ObservacoesSeparacao VARCHAR(200), DataLimite DateTime, CodClienteEntrega VARCHAR(20),
    CONSTRAINT PK_SYNC_CARRINHO PRIMARY KEY (CodCarrinho)
);
CREATE TABLE IF NOT EXISTS SYNC_CLIENTE(
    CodPessoaCliente             varchar(40)       NOT NULL,
    CodClienteAfv                varchar(20)       NULL,
    RazaoSocial                  varchar(200)      NULL,
    NomeFantasia                 varchar(200)      NULL,
    CNPJ                         varchar(30)       NULL,
    CodGrupoCliente              varchar(30)       NULL,
    CodSituacaoCliente           varchar(10)       NULL,
    CodRedeCliente               varchar(30)       NULL,
    CodCategoriaCliente          varchar(30)       NULL,
    Email                        varchar(200)      NULL,
    EmailNFE                     varchar(200)      NULL,
    Telefone1                    varchar(50)       NULL,
    Telefone2                    varchar(50)       NULL,
    Contato                      varchar(50)       NULL,
    InscricaoEstadual            varchar(30)       NULL,
    DataCadastro                 datetime          NULL,
    DataAlteracao                datetime          NULL,
    UltimoPedido                 varchar(500)      NULL,
    CodClasseRisco               varchar(20)       NULL,
    IndFatParcial                numeric(1, 0)     NULL,
    IndFatAntecipado             numeric(1, 0)     NULL,
    IndPrecoLiquido              numeric(1, 0)     NULL,
    CodCondicaoPagamento         varchar(100)      NULL,
    CodClienteEntrega            varchar(40)       NULL,
    DiasFatAntecipado            numeric(10, 0)    NULL,
    UsaClasseRisco               numeric(1, 0)     NULL,
    CreditoLiberado              numeric(1, 0)     NULL,
    IndAtivo                     numeric(1, 0)     NULL,
    IDExterno                    numeric(20, 0)    NULL,
    PercentualAjustePrecoItem    numeric(5, 2)     NULL,
    PermiteAjustePreco           numeric(1, 0)     NULL,
    CompraPrecoLiquido           numeric(1, 0)     NULL,
    LimiteCredito                numeric(10, 2)    NULL,
    ID                           numeric(12, 0)    NULL,
    CtrlDataOperacao             datetime          NULL, TipoVenda Varchar(100), ValorMinimoFrete NUMERIC(17,2), PercDescFrete numeric(5,2), CodigoSegmento VARCHAR(18), Segmento VARCHAR(50), Licenciamento varchar(1), RestricaoLocal VARCHAR(10), LimiteCreditoTotal NUMERIC(18,4), Prazo VARCHAR(4), DescontoCliente NUMERIC(17,2), PermiteAlterarCondicao INT, IndBloqueioPedido int, IndBloqueioFaturamento int, IndBloqueioExpedicao int, Markup NUMERIC(10,2),
    CONSTRAINT PK_SYNC_CLIENTE PRIMARY KEY (CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_CONDICAO_PAGAMENTO(
    CodCondicaoPagamento    varchar(100)      NOT NULL,
    Descricao               varchar(100)      NOT NULL,
    PrazoMedio              numeric(3, 0)     NULL,
    QtdParcela              numeric(3, 0)     NULL,
    ValorMinimoParcela      numeric(10, 2)    NULL,
    DescontoMaximo          numeric(5, 2)     NULL,
    IndAtivo                numeric(1, 0)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL, Acrescimo NUMERIC(10,3),
    CONSTRAINT PK_SYNC_CONDICAO_PAGAMENTO PRIMARY KEY (CodCondicaoPagamento)
);
CREATE TABLE IF NOT EXISTS SYNC_CONTATO(
    CodPessoaCliente    varchar(40)       NOT NULL,
    SeqContato          numeric(10, 0)    NOT NULL,
    Nome                varchar(100)      NOT NULL,
    DataNascimento      datetime          NULL,
    Email               varchar(100)      NULL,
    Cargo               varchar(50)       NULL,
    Telefone            varchar(20)       NULL,
    Fax                 varchar(20)       NULL,
    Celular             varchar(20)       NULL,
    Comunicacao         varchar(50)       NULL,
    Motivacao           varchar(50)       NULL,
    Orientacao          varchar(50)       NULL,
    SeqLoja             numeric(10, 0)    NULL,
    Observacao          varchar(200)      NULL,
    IndRecebeNfe        numeric(1, 0)     NULL,
    CodInstalacao       numeric(12, 0)    NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_CONTATO PRIMARY KEY (CodPessoaCliente, SeqContato)
);
CREATE TABLE IF NOT EXISTS SYNC_CRITICA_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    SeqCritica              numeric(5, 0)     NOT NULL,
    Critica                 varchar(500)      NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NULL,
    CodGradeItemCarrinho    numeric(10, 0)    NULL,
    CtrlOperacao            varchar(1)        NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_CRITICA_CARRINHO PRIMARY KEY (CodCarrinho, SeqCritica)
);
CREATE TABLE IF NOT EXISTS SYNC_DERIVACAO(
    CodDerivacao        varchar(20)       NOT NULL,
    Descricao           varchar(50)       NULL,
    CodSubGrade         int               NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_DERIVACAO PRIMARY KEY (CodDerivacao)
);
CREATE TABLE IF NOT EXISTS SYNC_DERIVACAO_GRADE(
    CodDerivacao        varchar(20)       NOT NULL,
    CodGrade            varchar(40)       NOT NULL,
    Ordem               numeric(7, 0)     NOT NULL,
    Qtd                 int               NULL,
    IndAtivo            numeric(1, 0)     NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_DERIVACAO_GRADE PRIMARY KEY (CodDerivacao, CodGrade)
);
CREATE TABLE IF NOT EXISTS SYNC_DESCONTO(
    CodDesconto           numeric(15, 0)    NOT NULL,
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoaCliente      varchar(40)       NOT NULL,
    CodGrupoCliente       varchar(10)       NULL,
    CodAtributo           varchar(200)      NULL,
    TipoAtributo          varchar(200)      NULL,
    PercentualDesconto    numeric(5, 2)     NULL,
    IDExterno             numeric(20, 0)    NULL,
    IndAtivo              numeric(1, 0)     NULL,
    Acumulador            numeric(10, 0)    NULL,
    Incidencia            varchar(1)        NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_SYNC_DESCONTO PRIMARY KEY (CodDesconto)
);
CREATE TABLE IF NOT EXISTS SYNC_DESCONTO_FAIXA(
    Faixa               varchar(50)       NOT NULL,
    DescontoMaximo      numeric(10, 2)    NULL,
    ValorInicial        numeric(10, 2)    NULL,
    ValorFinal          numeric(10, 2)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_DESCONTO_FAIXA PRIMARY KEY (Faixa)
);
CREATE TABLE IF NOT EXISTS SYNC_ENDERECO_CLIENTE(
    CodPessoaCliente    varchar(40)       NOT NULL,
    SeqEndereco         int               NOT NULL,
    UF                  varchar(200)        NULL,
    Cidade              varchar(60)       NULL,
    Endereco            varchar(100)      NULL,
    Numero              varchar(20)       NULL,
    Complemento         varchar(100)      NULL,
    Bairro              varchar(75)       NULL,
    Telefone            varchar(20)       NULL,
    Fax                 varchar(20)       NULL,
    CEP                 varchar(30)       NULL,
    IndComercial        int               NOT NULL,
    IndResidencial      int               NOT NULL,
    IndCobranca         int               NOT NULL,
    IndEntrega          int               NOT NULL,
    IndContato          int               NOT NULL,
    IndPrincipal        int               NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    Latitude            varchar(50)       NULL,
    Longitude           varchar(50)       NULL,
    CONSTRAINT PK_SYNC_ENDERECO_CLIENTE PRIMARY KEY (CodPessoaCliente, SeqEndereco)
);
CREATE TABLE IF NOT EXISTS SYNC_EVENTO(
    CodEvento           varchar(20)       NOT NULL,
    NomeEvento          varchar(50)       NOT NULL,
    IndAtivo            numeric(1, 0)     NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_EVENTO PRIMARY KEY (CodEvento)
);
CREATE TABLE IF NOT EXISTS SYNC_FABRICA(
    CodFabrica             varchar(20)       NOT NULL,
    Descricao              varchar(100)      NOT NULL,
    CodCondicaoEspecial    varchar(150)      NULL,
    Custom1                varchar(150)      NULL,
    Custom2                varchar(150)      NULL,
    Custom3                varchar(150)      NULL,
    Custom4                varchar(150)      NULL,
    Custom5                varchar(150)      NULL,
    IDExterno              numeric(20, 0)    NULL,
    ID                     numeric(12, 0)    NULL,
    CtrlDataOperacao       datetime          NULL, Sigla VARCHAR(30),
    CONSTRAINT PK_SYNC_FABRICA PRIMARY KEY (CodFabrica)
);
CREATE TABLE IF NOT EXISTS SYNC_FABRICA_SEMANAS(
    CodFabrica              varchar(20)       NOT NULL,
    CodSemana               numeric(10, 0)    NOT NULL,
    DataInicial             datetime          NOT NULL,
    DataFinal               datetime          NOT NULL,
    DataExibicao            datetime          NULL,
    QuantidadeTotal         numeric(10, 0)    NULL,
    QuantidadeDisponivel    numeric(10, 0)    NULL,
    IDExterno               numeric(20, 0)    NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_SYNC_FABRICA_SEMANAS PRIMARY KEY (CodFabrica, CodSemana)
);
CREATE TABLE IF NOT EXISTS SYNC_FATURAMENTO_MENSAL(
    CodCliente          varchar(40)       NOT NULL,
    CodRepresentante    varchar(31)       NOT NULL,
    AnoMes              datetime          NOT NULL,
    QtdTotal            numeric(12, 0)    NULL,
    ValorTotal          numeric(12, 2)    NULL,
    UltimaFatura        datetime          NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_FATURAMENTO_MENSAL PRIMARY KEY (CodCliente, CodRepresentante, AnoMes)
);
CREATE TABLE IF NOT EXISTS SYNC_FERIADO(
    Ano                 numeric(4, 0)     NOT NULL,
    Mes                 numeric(2, 0)     NOT NULL,
    Dia                 numeric(2, 0)     NOT NULL,
    CepInicial          numeric(8, 0)     NOT NULL,
    Descricao           varchar(30)       NOT NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_FERIADO PRIMARY KEY (Ano, Mes, Dia, CepInicial)
);
CREATE TABLE IF NOT EXISTS SYNC_FORMA_PAGAMENTO(
    CodFormaPagamento    varchar(20)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    ID                   numeric(12, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_SYNC_FORMA_PAGAMENTO PRIMARY KEY (CodFormaPagamento)
);
CREATE TABLE IF NOT EXISTS SYNC_FRETE(
    CodTipoFrete        varchar(2)        NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_FRETE PRIMARY KEY (CodTipoFrete)
);
CREATE TABLE IF NOT EXISTS SYNC_GRADE(
    CodGrade            varchar(20)       NOT NULL,
    Descricao           varchar(100)      NOT NULL,
    TamanhoCaixa        int               NULL,
    IndAtivo            int               NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, QtdMultipla numeric(10,0), TipoGrade varchar(200), Padrao varchar(10),
    CONSTRAINT PK_SYNC_GRADE PRIMARY KEY (CodGrade)
);
CREATE TABLE IF NOT EXISTS SYNC_GRADE_ITEM_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NOT NULL,
    CodGradeItemCarrinho    numeric(10, 0)    NOT NULL,
    CodDerivacao            varchar(20)       NOT NULL,
    Qtd                     decimal(8, 0)     NOT NULL,
    CodInstalacao           numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    Excluido                int               NULL, CodProdutoSku VARCHAR(50) NULL, QtdNaGrade numeric(12,0),
    CONSTRAINT PK_SYNC_GRADE_ITEM_CARRINHO PRIMARY KEY (CodCarrinho, CodItemCarrinho, CodGradeItemCarrinho)
);
CREATE TABLE IF NOT EXISTS SYNC_GRADE_ITEM_PEDIDO(
    CodPedido             varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodGradeItemPedido    varchar(4)        NOT NULL,
    CodDerivacao          varchar(7)        NOT NULL,
    Qtd                   numeric(14, 5)    NULL,
    QtdFaturada           numeric(14, 5)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    Excluido              int               NULL,
	QtdEntregue           numeric(14, 5)    NULL,
	QtdCancelado           numeric(14, 5)    NULL,
	QtdAEntregar           numeric(14, 5)    NULL,
	QtdEmbalada           numeric(14, 5)    NULL, QtdDevolvido Numeric(12,0),
    CONSTRAINT PK_SYNC_GRADE_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodGradeItemPedido)
);
CREATE TABLE IF NOT EXISTS SYNC_GRADE_MODELO(
    CodGrade                varchar(20)       NOT NULL,
    CodModelo               varchar(20)       NOT NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_SYNC_GRADE_MODELO PRIMARY KEY (CodGrade, CodModelo)
);
CREATE TABLE IF NOT EXISTS SYNC_GRUPO_CLIENTE(
    CodGrupoCliente     varchar(30)       NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    Desconto            numeric(5, 2)     NULL,
    IDExterno           numeric(20, 0)    NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    DescricaoGrupo      varchar(150)      NULL,
    CONSTRAINT PK_SYNC_GRUPO_CLIENTE PRIMARY KEY (CodGrupoCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_HISTORICO_VENDA(
    Filial              varchar(50)       NOT NULL,
    NumeroVenda         varchar(40)       NOT NULL,
    DataVenda           datetime          NOT NULL,
    CodCliente          varchar(40)       NOT NULL,
    CodRepresentante    varchar(31)       NOT NULL,
    TotalVenda          numeric(12, 2)    NOT NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_HISTORICO_VENDA PRIMARY KEY (Filial, NumeroVenda, DataVenda, CodCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_CARRINHO(
    CodCarrinho             varchar(20)       NOT NULL,
    CodItemCarrinho         numeric(10, 0)    NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
	DataEntrega		        datetime          NULL,
    CodDeposito             varchar(20)       NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(4, 0)     NULL,
    QtdTotal                numeric(8, 0)     NULL,
    ValorUnitario           numeric(12, 2)    NULL,
    ValorUnitarioLiquido    numeric(12, 2)    NULL,
    PercDesc                numeric(12, 2)    NULL,
    PercDesc1               numeric(12, 2)    NULL,
    PercDesc2               numeric(12, 2)    NULL,
    PercDesc3               numeric(12, 2)    NULL,
    PercDesc4               numeric(12, 2)    NULL,
    CodInstalacao           numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    ID                      numeric(12, 0)    NULL,
    Excluido                int               NULL, CodKit varchar(200), CodItemProntaEntrega varchar(200), CodTabelaPreco varchar(200), DataEstoque DateTime, Tipo varchar(200), QtdNaCaixa numeric(10,0), TipoGradeIncluida varchar(200), UsaDescontoItem INT, Comissao Numeric(10,2), FatorKit NUMERIC(10,0), PedidoMae VARCHAR(50), CoeficienteUf Numeric(10,2), CoeficienteSegmento Numeric(10,2), CoeficientePrazo Numeric(10,2), QtdDisponivel INT, DataAlocacao DateTime, CodCarrinhoOriginal VARCHAR(50), QtdDistribuida INT, IndEstoqueValidado INT, DescontoKit NUMERIC(10,2), AcrescimoKit NUMERIC(10,2), CodCarrinhoAlocado VARCHAR(50), StatusFilho VARCHAR(50), NotaFilho VARCHAR(50), CodCarrinhoDestino VARCHAR(50), DataEmissaoOriginal DATETIME, DataEntregaOriginal DATETIME, DataEstoqueOriginal DATETIME, QtdTotalOriginal NUMERIC(8,0), StatusEstoque VARCHAR(100), DataDisponibilidade VARCHAR(50), PercDesc5 NUMERIC(12,2), ValorUnitarioLiquidoOriginal NUMERIC(17,2), ValorUnitarioLiquidoDif NUMERIC(17,2), Markup NUMERIC(10,4), IsAplicaMarkup INT, Localizacao VARCHAR(50), Estabelecimento VARCHAR(50), NomeLoja VARCHAR(100), Agrupador VARCHAR(60), ItemSemGrade INT,
    CONSTRAINT PK_SYNC_ITEM_CARRINHO PRIMARY KEY (CodCarrinho, CodItemCarrinho)
);
CREATE TABLE IF NOT EXISTS "SYNC_ITEM_PEDIDO_TMP"(
    CodPedido               varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    CodColecao              varchar(20)       NULL,
    CodLancamento           varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    QtdTotal                numeric(38, 5)    NULL,
    QtdFaturada             numeric(38, 5)    NULL,
    ValorUnitario           numeric(15, 2)    NULL,
    ValorUnitarioLiquido    numeric(15, 2)    NULL,
    ValorTotal              numeric(38, 6)    NULL,
    CodEmpresa              varchar(4)        NULL,
    CodFilial               varchar(4)        NULL,
    SerieNF                 varchar(6)        NULL,
    NumeroNF                varchar(15)        NULL,
    PercentualDesconto      numeric(5, 2)     NULL,
    PerDs1                  numeric(5, 2)     NULL,
    PerDs2                  numeric(5, 2)     NULL,
    PerDs3                  numeric(5, 2)     NULL,
    PerDs4                  numeric(5, 2)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    UnidadeMedida           varchar(20)       NULL,
    Cor                     varchar(10)       NULL,
    AnoPedido               varchar(5)        NULL,
    ValorAlterado           varchar(2)        NULL,
    CodClassificacaoItem    varchar(10)       NULL,
    Excluido                int               NULL, FatorKit NUMERIC(10,0), Codkit VARCHAR(200), QtdSolicitada numeric(10,0), QtdDisponivel numeric(10,0),
    CONSTRAINT PK_SYNC_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido)
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_PRONTA_ENTREGA(
    CodItemProntaEntrega    varchar(50)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    Quantidade              numeric(38, 5)    NULL,
    CodDeposito             varchar(20)       NULL,
    CodFabrica              varchar(20)       NULL,
    DataDisponibilidade     datetime          NULL,
    Estabelecimento         varchar(150)      NULL,
    Agrupador               varchar(150)      NULL,
    IDExterno               numeric(10, 0)    NULL,
    ID                      numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL, CodBarra VARCHAR(100) NULL, Cor   varchar(200), Site   varchar(200), Configuracao   varchar(200), Localizacao   varchar(200), NumeroItem   varchar(200), QuantidadeEstoqueFuturo   NUMERIC(38,5), QtdOriginal NUMERIC(38,0), IndEstoqueFuturo INT,
    CONSTRAINT PK_SYNC_ITEM_PRONTA_ENTREGA PRIMARY KEY (CodItemProntaEntrega)
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_TABELA_PRECO(
    CodTabelaPreco      varchar(10)       NOT NULL,
    CodProduto          varchar(100)      NOT NULL,
    PercentualComissao  numeric(10, 4)    NULL,
	Markup              numeric(10, 4)    NULL,
	Preco               numeric(10, 4)    NULL,
    PrecoSugestao       numeric(10, 4)    NULL,
    IndPromocional      numeric(1, 0)     NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, PrecoOriginal NUMERIC(17,2), PrecoPVL NUMERIC(17,2), DataPrecoFim DATETIME, HabilitaVenda VARCHAR(5), HabilitaVendaPE VARCHAR(5), DataEntregaInicial DATETIME, DataEntregaFinal DATETIME, Desconto NUMERIC(12,2),
    CONSTRAINT PK_SYNC_ITEM_TABELA_PRECO PRIMARY KEY (CodTabelaPreco, CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_MARCA(
    CodMarca            varchar(15)       NOT NULL,
    Descricao           varchar(30)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, CorPrimaria VARCHAR(50), CorDestaque VARCHAR(50), CorButtonNiveis  VARCHAR(50), CorFontButtonNiveis  VARCHAR(50), CodTabelaPreco  VARCHAR(100), ConsultaSoComAtendimento  INTEGER, PercentualDescontoPermitido  VARCHAR(100),
    CONSTRAINT PK_SYNC_MARCA PRIMARY KEY (CodMarca)
);
CREATE TABLE IF NOT EXISTS SYNC_MARCA_CLIENTE(
    CodMarca                  varchar(15)       NOT NULL,
    CodPessoaCliente          varchar(40)       NOT NULL,
    CodPessoaRepresentante    varchar(40)       NOT NULL,
    CodPessoaVendedor         varchar(40)       NULL,
    CodPessoaVendedorSeg      varchar(40)       NULL,
    CodTabelaPreco            varchar(10)       NULL,
    CodCondicaoPagamento      varchar(100)      NULL,
    CodFormaPagamento         varchar(30)       NULL,
    CodListaPreco             varchar(5)        NULL,
    CodTransportadora         varchar(30)       NULL,
    CodRedespacho             varchar(30)       NULL,
    IndBloqueioPedido         int               NOT NULL,
    TnsPedido                 varchar(5)        NULL,
    AcePar                    varchar(1)        NULL,
    Custom1                   int               NULL,
    Custom2                   int               NULL,
    Custom3                   int               NULL,
    ID                        numeric(12, 0)    NULL,
    CtrlDataOperacao          datetime          NULL, CodPessoaGerente VARCHAR(40) NULL,
    CONSTRAINT PK_SYNC_MARCA_CLIENTE PRIMARY KEY (CodMarca, CodPessoaCliente, CodPessoaRepresentante)
);
CREATE TABLE IF NOT EXISTS SYNC_MARKETING(
    CodMarketing        numeric(8, 0)     NOT NULL,
    CodTipoMarketing    decimal(2, 0)     NOT NULL,
    CodMarca            varchar(15)       NULL,
    Titulo              varchar(100)      NULL,
    Descricao           varchar(200)      NULL,
    TipoArquivo         varchar(3)        NULL,
    NomeArquivo         varchar(255)      NULL,
    CodColecao          varchar(10)       NULL,
    IndAtivo            int               NOT NULL,
    IndDestaque         int               NOT NULL,
    Publicacao          datetime          NULL,
    ImagemArquivo       blob              NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_MARKETING PRIMARY KEY (CodMarketing)
);
CREATE TABLE IF NOT EXISTS SYNC_MARKETING_MODELO(
    CodMarketing        numeric(8, 0)     NOT NULL,
    CodMarca            varchar(15)       NOT NULL,
    CodModelo           varchar(20)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_MARKETING_MODELO PRIMARY KEY (CodMarketing, CodMarca, CodModelo)
);
CREATE TABLE IF NOT EXISTS SYNC_META(
    CodMeta               varchar(50)       NOT NULL,
    CodRepresentante      varchar(200)      NULL,
	Descricao			  varchar(200)      NULL,
	Meta				  numeric(14,4)     NULL,
	Realizado		      numeric(14,4)     NULL,
	IndAtivo		      numeric(10,0)     NULL,
    VigenciaInicial       datetime          NULL,
    VigenciaFinal         datetime          NULL,
    CtrlDataOperacao      datetime          NULL,
    ID                    numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_META PRIMARY KEY (CodMeta)
);
CREATE TABLE IF NOT EXISTS SYNC_MODELO(
    CodMarca               varchar(15)       NOT NULL,
    CodModelo              varchar(20)       NOT NULL,
    Descricao              varchar(200)      NULL,
    CodProdutoFoto         varchar(100)      NULL,
    Ranking                int               NULL,
    IndMidia               int               NULL,
    CodFilial              varchar(4)        NULL,
    DataVigenciaInicial    datetime          NULL,
    DataVigenciaFinal      datetime          NULL,
    DataEntregaInicial     datetime          NULL,
    DataEntregaFinal       datetime          NULL,
    Empresa                varchar(20)       NULL,
    CodigoBarra            varchar(50)       NULL,
    CodGrade               varchar(20)       NULL,
    ID                     numeric(12, 0)    NULL,
    CtrlDataOperacao       datetime          NULL, TamanhosPossiveis VARCHAR(100), CodLinha VARCHAR(10),
    CONSTRAINT PK_SYNC_MODELO PRIMARY KEY (CodMarca,  CodModelo)
);
CREATE TABLE IF NOT EXISTS SYNC_MUNICIPIO(
    CodMunicipio        numeric(10, 0)    NOT NULL,
    NomeMunicipio       varchar(100)      NOT NULL,
    Uf                  varchar(2)        NOT NULL,
    IndCapital          numeric(1, 0)     NOT NULL,
    Populacao           numeric(10, 0)    NULL,
    Classificacao       varchar(1)        NULL,
    IPC                 numeric(15, 5)    NULL,
    IDExterno           numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, MinimoFobClienteNovo numeric(12,4), MinimoFob numeric(12,4), MinimoCIF numeric(12,4), ParcelaMinima numeric(12,4),
    CONSTRAINT PK_SYNC_MUNICIPIO PRIMARY KEY (CodMunicipio)
);
CREATE TABLE IF NOT EXISTS SYNC_NOTA_FISCAL(
    CodEmpresa               varchar(20)       NOT NULL,
    NumeroNF                 varchar(16)       NOT NULL,
    SerieNF                  varchar(10)       NOT NULL,
    CodNotaFiscal            numeric(12, 0)    NULL,
    CodPessoaCliente         varchar(40)       NOT NULL,
    DataEmissao              datetime          NOT NULL,
    DataEntrega              datetime          NULL,
    CodSituacaoNotaFiscal    numeric(8, 0)     NOT NULL,
    QtdTotal                 numeric(14, 5)    NULL,
    ValorTotal               numeric(15, 2)    NULL,
    CodFilial                varchar(4)        NOT NULL,
    Custom1                  varchar(150)      NULL,
    Custom2                  varchar(150)      NULL,
    Custom3                  varchar(150)      NULL,
    Custom4                  varchar(150)      NULL,
    Custom5                  varchar(150)      NULL,
    ID                       numeric(10, 0)    NULL,
    CtrlDataOperacao         datetime          NULL,
    CONSTRAINT PK_SYNC_NOTA_FISCAL PRIMARY KEY (CodEmpresa, NumeroNF, SerieNF)
);
CREATE TABLE IF NOT EXISTS SYNC_OBSERVACAO_ITEM_PEDIDO(
    CodPedido           varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)        NOT NULL,
    CodObservacao       varchar(10)       NOT NULL,
    Observacao          varchar(75)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_OBSERVACAO_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodObservacao)
);
CREATE TABLE IF NOT EXISTS SYNC_PARAMETRO(
    CodParametro        varchar(20)       NOT NULL,
    Valor               varchar(100)      NOT NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_PARAMETRO PRIMARY KEY (CodParametro)
);
CREATE TABLE IF NOT EXISTS SYNC_PEDIDO(
    CodPedido                      varchar(30)       NOT NULL,
    CodCarrinho                    varchar(30)       NULL,
    CodMarca                       varchar(15)       NULL,
    CodPessoaCliente               varchar(40)       NOT NULL,
    CodPessoaRepresentante         varchar(40)       NOT NULL,
    CodPessoaPreposto              varchar(40)       NULL,
    CodSituacaoPedido              varchar(30)       NOT NULL,
    CodTipoPedido                  varchar(30)       NOT NULL,
    CodUsuario                     numeric(8, 0)     NULL,
    CodTabelaPreco                 varchar(20)       NULL,
    CodTabelaPrecoPVL              varchar(20)       NULL,
    CodCondicaoPagamento           varchar(100)      NULL,
    CodAtendimento                 varchar(30)       NULL,
    CodGrupoProduto                varchar(20)       NULL,
    CodPromocao                    varchar(20)       NULL,
    DataEmissao                    datetime          NULL,
    DataEntrega                    datetime          NULL,
    QtdTotal                       int               NULL,
    ValorTotal                     numeric(20, 4)    NULL,
    OrdemCompra                    varchar(50)       NULL,
    Observacoes                    varchar(500)      NULL,
    CodLinha                       varchar(30)       NULL,
    PercentualComissaoRep          numeric(20, 4)    NULL,
    Email                          varchar(100)      NULL,
    CodFilial                      varchar(30)       NULL,
    CodCategoriaCliente            varchar(30)       NULL,
    CodFormaPagamento              varchar(20)       NULL,
    CodListaPreco                  varchar(5)        NULL,
    CodTransportadora              varchar(30)       NULL,
    CodRedespacho                  varchar(30)       NULL,
    TnsPedido                      varchar(5)        NULL,
    AcePar                         varchar(1)        NULL,
    IndFaturamentoAntecipado       int               NULL,
    CodInstalacao                  int               NULL,
    NumeroNF                       varchar(30)       NULL,
    DiasBonificacao                numeric(10, 0)    NULL,
    AceitaFaturamentoAntecipado    numeric(1, 0)     NULL,
    CodSemana                      varchar(20)       NULL,
    DataCadastro                   datetime          NULL,
    ID                             numeric(12, 0)    NULL,
    CtrlDataOperacao               datetime          NULL,
    PercentualDesconto             numeric(5, 0)     NULL,
    CodPedidoRepresentante         varchar(20)       NULL,
    CodEvento                      varchar(20)       NULL,
    CodTipoFrete                   varchar(2)        NULL, PedidoMae VARCHAR(50), IndPedidoMae INT,
    CONSTRAINT PK_SYNC_PEDIDO PRIMARY KEY (CodPedido)
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA(
    CodPessoa               varchar(40)       NOT NULL,
    Nome                    varchar(250)      NULL,
    CodTipoPessoa           varchar(1)        NOT NULL,
	CNPJ                    varchar(20)		  NULL,
    CodCondicaoPagamento    varchar(100)      NULL,
    PercentualDesconto      decimal(5, 2)     NULL,
	PercentualComissaoBase  decimal(5, 2)     NULL,
    IndAtivo                int               NOT NULL,
    Comissao                numeric(5, 2)     NULL,
    Email                   varchar(200)      NULL,
    CodPessoaERP            varchar(31)       NULL,
    CodPessoaAFV            varchar(31)       NULL,
    Custom1                 varchar(150)      NULL,
    Custom2                 varchar(150)      NULL,
    CodTabelaPreco          varchar(10)       NULL,
    CodPessoaTransportadora varchar(40)       NULL,
    CodPessoaRedespacho     varchar(40)       NULL,
    Telefone1               varchar(20)       NULL,
    ID                      numeric(13, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CONSTRAINT PK_SYNC_PESSOA PRIMARY KEY (CodPessoa)
);
CREATE TABLE IF NOT EXISTS SYNC_PRAZO_ADICIONAL(
    CodTipoPedido              varchar(30)       NOT NULL,
    DiasPrazoAdicional         numeric(10, 0)    NOT NULL,
    DiasIni                    numeric(4, 0)     NOT NULL,
    DiasFim                    numeric(4, 0)     NOT NULL,
    Percentual                 numeric(5, 2)     NOT NULL,
    IndAtivo                   numeric(1, 0)     NOT NULL,
    AbatimentoComissao         numeric(5, 2)     NULL,
    IncidenciaRepresentante    numeric(5, 0)     NULL,
    IncidenciaCliente          numeric(5, 0)     NULL,
    IncidenciaGrupo            numeric(5, 0)     NULL,
    IDExterno                  numeric(10, 0)    NULL,
    ID                         numeric(12, 0)    NULL,
    CtrlDataOperacao           datetime          NULL,
    CONSTRAINT PK_SYNC_PRAZO_ADICIONAL PRIMARY KEY (CodTipoPedido, DiasPrazoAdicional)
);
CREATE TABLE IF NOT EXISTS SYNC_PRAZO_CLIENTE(
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoaCliente      varchar(40)       NOT NULL,
    DiasPrazoAdicional    numeric(10, 0)    NOT NULL,
    IDExterno             numeric(10, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_SYNC_PRAZO_CLIENTE PRIMARY KEY (CodTipoPedido, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_PRAZO_REPRESENTANTE(
    CodTipoPedido         varchar(30)       NOT NULL,
    CodPessoa             varchar(40)       NOT NULL,
    DiasPrazoAdicional    numeric(10, 0)    NOT NULL,
    IDExterno             numeric(10, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_SYNC_PRAZO_REPRESENTANTE PRIMARY KEY (CodTipoPedido, CodPessoa)
);
CREATE TABLE IF NOT EXISTS SYNC_PRODUTO(
    CodProduto                 varchar(100)      NOT NULL,
    CodMarca                   varchar(15)       NOT NULL,
    CodModelo                  varchar(20)       NOT NULL,
    Descricao                  varchar(200)      NULL,
    DescricaoCompleta          varchar(8000)      NULL,
    DescricaoMaterial          varchar(200)      NULL,
    DescricaoCor               varchar(200)      NULL,
	Situacao                   varchar(200)      NULL,
    VendaBloqueada             int               NOT NULL,
    DisponivelRepresentante    numeric(1, 0)     NULL,
	CodBarra                   varchar(13)       NULL,
    Ranking                    int               NULL,
    PrecoVenda                 numeric(10, 2)    NULL,
	CodProdutoFoto             varchar(100)      NULL,
	IndProntaEntrega           int               NOT NULL,
    IndPromocional             numeric(1, 0)     NULL,
    IndNovidade                numeric(1, 0)     NULL,
    DataFinalNovidade          datetime          NULL,
    PossuiFoto                 int               NOT NULL,
    IndMidia                   int               NOT NULL,
    Dimensoes                  varchar(100)      NULL,
    Peso                       numeric(10, 2)    NULL,
    CodGrade                   varchar(20)       NULL,
    Custom1                    nchar(150)        NULL,
    Custom2                    varchar(150)      NULL,
    Custom3                    varchar(150)      NULL,
    TamanhoInicial             varchar(20)       NULL,
    TamanhoFinal               varchar(20)       NULL,
    UnidadeMedida              varchar(20)       NULL,
    Acabamento                 varchar(40)       NULL,
    TipoAcabamento             varchar(50)       NULL,
	DataInicioVendas           datetime          NULL,
	DataFimVendas              datetime          NULL,
	Composicao                 varchar(400)       NULL,
	EAN                        varchar(100)       NULL,
	Novo                       varchar(100)       NULL,
	ID                         bigint            NULL,
    CtrlDataOperacao           datetime          NULL, Html BLOB, IndKit int, QtdMultipla numeric(12,0), QtdMultiplaEncaixotamento varchar(100), Cor varchar(100), CodProdutoRelacionado varchar(100), ComposicaoCabedal varchar(400), ComposicaoSolado varchar(400), DescricaoReduzida varchar(200), Tipo varchar(200), IndPrivateLabel INT, IndTamanhoGrande INT, Familia VARCHAR(50), RestricaoLocal VARCHAR(10), DataMinima DATETIME, ExibirSemSaldo INT, IndCampeaoVenda INT, IDProduto INT, IDModelo INT, IDLinha INT, IDSubCategoria INT, IDCategoria INT, IndEstoqueAvulso INT, IndMidiaAux INT, IndRecomendacao INT,
    CONSTRAINT PK_SYNC_PRODUTO PRIMARY KEY (CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_SITUACAO_CLIENTE(
    CodSituacaoCliente    varchar(10)       NOT NULL,
    Descricao             varchar(50)       NOT NULL,
    IDExterno             numeric(20, 0)    NULL,
    ID                    numeric(12, 0)    NULL,
    CtrlDataOperacao      datetime          NULL,
    CONSTRAINT PK_SYNC_SITUACAO_CLIENTE PRIMARY KEY (CodSituacaoCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_SITUACAO_PEDIDO(
    CodSituacaoPedido    varchar(30)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    OrdemExibicao        numeric(2, 0)     NULL,
    ID                   numeric(12, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_SYNC_SITUACAO_PEDIDO PRIMARY KEY (CodSituacaoPedido)
);
CREATE TABLE IF NOT EXISTS SYNC_SITUACAO_TITULO(
    CodSituacaoTitulo    varchar(40)       NOT NULL,
    Descricao            varchar(50)       NOT NULL,
    ID                   numeric(10, 0)    NULL,
    CtrlDataOperacao     datetime          NULL,
    CONSTRAINT PK_SYNC_SITUACAO_TITULO PRIMARY KEY (CodSituacaoTitulo)
);
CREATE TABLE IF NOT EXISTS SYNC_TABELA_PRECO(
    CodTabelaPreco      varchar(10)       NOT NULL,
    Moeda               varchar(10)       NOT NULL,
    Descricao           varchar(45)       NOT NULL,
    Tipo                varchar(100)      NULL,
    IndAtivo            int               NOT NULL,
    FinalVigencia       datetime          NULL,
    InicioVigencia      datetime          NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_TABELA_PRECO PRIMARY KEY (CodTabelaPreco)
);
CREATE TABLE IF NOT EXISTS SYNC_TABELA_PRECO_INDICE(
    CodTabelaPreco      varchar(10)       NOT NULL,
	Markup              numeric(10, 4)    NOT NULL,
	PercentualComissao  numeric(10, 4)    NULL,
	IndAtivo            int               NOT NULL,
    VigenciaInicial     datetime          NULL,
    VigenciaFinal       datetime          NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_TABELA_PRECO PRIMARY KEY (CodTabelaPreco,Markup)
);
CREATE TABLE IF NOT EXISTS SYNC_TIPO_MARKETING(
    CodTipoMarketing    decimal(2, 0)     NOT NULL,
    Descricao           varchar(200)      NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_TIPO_MARKETING PRIMARY KEY (CodTipoMarketing)
);
CREATE TABLE IF NOT EXISTS SYNC_TIPO_PEDIDO(
    CodTipoPedido       varchar(30)       NOT NULL,
    Descricao           varchar(50)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, ValorMinimo NUMERIC(10,2), TipoPedido VARCHAR(10), IndValidaPrazo INT,
    CONSTRAINT PK_SYNC_TIPO_PEDIDO PRIMARY KEY (CodTipoPedido)
);
CREATE TABLE IF NOT EXISTS SYNC_TIPO_PESSOA(
    CodTipoPessoa       varchar(1)     NOT NULL,
    Descricao           varchar(20)    NOT NULL,
    ID                  int            NULL,
    CtrlDataOperacao    datetime       NULL,
    CONSTRAINT PK_SYNC_TIPO_PESSOA PRIMARY KEY (CodTipoPessoa)
);
CREATE TABLE IF NOT EXISTS SYNC_TITULO(
	[CodEmpresa] [varchar](4) NOT NULL,
	[CodFilial] [varchar](4) NOT NULL,
	[NumeroTitulo] [varchar](30) NOT NULL,
	[CodPessoaCliente] [varchar](40) NOT NULL,
	[CodSituacaoTitulo] [varchar](40) NOT NULL,
	[CodPessoaRepresentante] [varchar](40) NULL,
	[NumeroTituloBanco] [varchar](20) NULL,
	[Tipo] [varchar](3) NOT NULL,
	[CodPortador] [varchar](30) NULL,
	[DataVencimento] [datetime] NULL,
	[DataPagamento] [datetime] NULL,
	[ValorAberto] [numeric](15, 2) NULL,
	[ValorTotal] [numeric](15, 2) NULL,
	[ValorPago] [numeric](15, 2) NULL,
	[DataEmissao] [datetime] NULL,
	[CodFilialNF] [varchar](4) NOT NULL,
	[NumeroNF] [varchar](20) NOT NULL,
	[SerieNF] [varchar](3) NULL,
	[ID] [numeric](10, 0)  NOT NULL,
	[CtrlDataOperacao] [datetime] NULL,
    CONSTRAINT PK_SYNC_TITULO PRIMARY KEY (CodEmpresa, CodFilial, NumeroTitulo)
);
CREATE TABLE IF NOT EXISTS SYNC_TRANSPORTADORA_REP(
    CodTransportadoraRep       varchar(40)       NOT NULL,
    CodFabrica                 varchar(20)       NOT NULL,
    CodPessoaRepresentante     varchar(40)       NOT NULL,
    CodPessoaTransportadora    varchar(40)       NOT NULL,
    CodMunicipio               numeric(10, 0)    NULL,
    CodPortador                varchar(10)       NULL,
    UF                         varchar(2)        NULL,
    CtrlDataOperacao           datetime          NULL,
    ID                         numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_TRANSPORTADORA_REP PRIMARY KEY (CodTransportadoraRep)
);
CREATE TABLE IF NOT EXISTS SYNC_UF(
    Uf                  varchar(2)        NOT NULL,
    Descricao           varchar(40)       NULL,
    ValorMinimo         numeric(10, 2)    NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL, PercentualDesconto Numeric(10,2),
    CONSTRAINT PK_SYNC_UF PRIMARY KEY (Uf)
);
CREATE TABLE IF NOT EXISTS SYNC_USUARIO(
    CodUsuario          numeric(10, 0)    NULL,
    CodPessoa           varchar(40)       NOT NULL,
    Login               varchar(30)       NULL,
    Senha               varchar(20)       NULL,
    IndAtivo            int               NOT NULL,
    CodTabelaPreco      varchar(30)       NULL,
    CodMarca            varchar(15)       NULL,
    TipoMercado         varchar(1)        NULL,
    FazPedidoIpad       numeric(1, 0)     NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, SenhaCripto VARCHAR(50), PermiteForcarImplantacao INT,
    CONSTRAINT PK_SYNC_USUARIO PRIMARY KEY (CodUsuario)
);
CREATE TABLE IF NOT EXISTS SYNC_USUARIO_CLIENTE(
    CodUsuario          numeric(10, 0)    NOT NULL,
    CodPessoaCliente    varchar(40)       NOT NULL,
    CONSTRAINT PK_SYNC_USUARIO_CLIENTE PRIMARY KEY (CodUsuario, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_PRODUTO(
    CodProdutoFoto  VARCHAR(20)  NOT NULL,
    CodProduto      VARCHAR(20) NULL,
	CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
	IDExterno       VARCHAR(20) NULL,
    Imagem          BLOB,
    ID              INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_PRODUTO_MINI(
    CodProdutoFoto        VARCHAR(20)  NOT NULL,
    CodProduto            VARCHAR(20) NULL,
    CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	IDExterno       VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem                BLOB,
    ID                    INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_PRODUTO_EXTRA(
    CodProdutoFoto    VARCHAR(20) NOT NULL,
    CodProduto        VARCHAR(20) NULL,
    CodMarca        VARCHAR(20) NULL,
	CtrlOperacao    VARCHAR(20) NULL,
	IDExterno       VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem            BLOB,
    ID                INT,
	PRIMARY KEY(`CodProdutoFoto`,`ID`)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_MARCA (
    CodFotoMarca VARCHAR(20) PRIMARY KEY  NOT NULL ,
    CodMarca VARCHAR(8),
    CodFoto VARCHAR(100),
	CtrlOperacao     VARCHAR(20) NULL,
	CtrlDataOperacao datetime NULL,
    Imagem BLOB,
    ID INTEGER
);
CREATE TABLE IF NOT EXISTS SYNC_CLIENTE_CONDICAO_PAGAMENTO
(
    CodCondicaoPagamento     varchar(200)       NOT NULL,
    CodPessoaCliente    varchar(200)       NOT NULL,
    ID                  numeric(12, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_CLIENTE_CONDICAO_PAGAMENTO PRIMARY KEY (CodCondicaoPagamento, CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_CALCULO_PRECO
(
    Chave  varchar(200) NOT NULL,
    Marca varchar(200) NOT NULL,
	Origem varchar(200) NOT NULL,
	UFOrigem varchar(200) NOT NULL,
	UFDestino varchar(200) NOT NULL,
	Desconto numeric(12, 4) NOT NULL,
	ICMS numeric(12, 4) NOT NULL,
    CtrlDataOperacao DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_SYNC_CALCULO_PRECO PRIMARY KEY (ID)
 );
CREATE TABLE IF NOT EXISTS SYNC_PRODUTO_GRADE
(
    CodProduto  varchar(200) NOT NULL,
    CodGrade varchar(200) NOT NULL,
	Tamanhos varchar(200) NOT NULL,
    CtrlDataOperacao DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_SYNC_PRODUTO_GRADE PRIMARY KEY (CodProduto, CodGrade)
 );
CREATE TABLE IF NOT EXISTS SYNC_NIVEL(
    CodNivel            varchar(18)     NOT NULL,
	Ordem				int				NOT NULL,
    Titulo              varchar(200)    NULL,
	Descricao           varchar(200)    NULL,
	FiltroCatalogo		int				NULL,
	QuebraPedido    	int				NULL,
	ValidaMultiplos  	int				NULL,
	ExibirNoDetalhe		int				NULL,
	PermiteSelecaoMultipla	int				NULL,
	SegmentaCliente		int				NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL, IndTecnologia bit NULL, DefineDesconto int null, DefinePreco int null, RecarregaCatalogo int null, IndDetalheMaterial bit NULL, FiltroCatalogoSortido varchar(100) null, IndGeraCatalogo varchar(100) null, IndObrigatorioGeraCatalogo varchar(100) null, IndPermiteMultiploGeraCatalogo varchar(100) null, OrdemGeraCatalogo numeric(10,0), OrdemPE INT,
    CONSTRAINT PK_SYNC_NIVEL PRIMARY KEY (CodNivel)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_ATRIBUTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Descricao           varchar(200)    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_QUANTIDADE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Quantidade          numeric(15,0)   NULL,
    IndAtivo		    int			    NULL,
	IndQtdMultipla      int			    NULL,
	IndQtdMinima        int			    NULL,
	IndValidaPorItem    int			    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_COTA(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	Quantidade          numeric(15,0)   NULL,
    DataInicial		    DateTime	    NULL,
	DataFinal		    DateTime	    NULL,
	DataInicialVenda    DateTime	    NULL,
	DataFinalVenda	    DateTime	    NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_ATRIBUTO PRIMARY KEY (CodNivel,CodAtributo)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_GRADE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodGrade			varchar(200)	NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_GRADE PRIMARY KEY (CodNivel,CodAtributo,CodGrade)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_PRODUTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodProduto			varchar(200)	NOT NULL,
	IndAtivo             int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_PRODUTO PRIMARY KEY (CodNivel,CodAtributo,CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA_NIVEL(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoa			varchar(200)	NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_PRODUTO PRIMARY KEY (CodNivel,CodAtributo,CodPessoa)
);
CREATE TABLE IF NOT EXISTS SYNC_GERENTE_VENDEDOR(
    CodPessoaGerente       varchar(40)  NOT NULL,
	CodPessoaRepresentante varchar(40)  NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_GERENTE_VENDEDOR PRIMARY KEY (CodPessoaGerente,CodPessoaRepresentante)
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA_TABELA_PRECO(
    CodPessoa           varchar(200)      NOT NULL,
	CodTabelaPreco      varchar(200)      NOT NULL,
	IndAtivo            numeric(12, 4)    NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_SYNC_PESSOA_TABELA_PRECO PRIMARY KEY (CodPessoa, CodTabelaPreco)
);
CREATE TABLE IF NOT EXISTS SYNC_PRAZO(
    DiasPrazoMedio	  varchar(200)       NOT NULL,
	Descricao     varchar(200)       NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL, CoeficientePrazo NUMERIC(10,3), Dias VARCHAR(3),
    CONSTRAINT PK_SYNC_PRAZO PRIMARY KEY (DiasPrazoMedio)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_CLIENTE(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoaCliente	varchar(200)	NOT NULL,
	IndAtivo            int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_CLIENTE PRIMARY KEY (CodNivel,CodAtributo,CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_SINCRONIZACAO_USUARIO (
    CodUsuario Number(10) NULL,
    DataUltimaSincronizacao DateTime NULL,
    CONSTRAINT PK_SINCRONIZACAO_USUARIO PRIMARY KEY (CodUsuario)
);
CREATE TABLE IF NOT EXISTS TBT_LISTA_GENERICA(
	Codigo              numeric(10, 0)    NOT NULL,		
    CodTabela			varchar(200)      NOT NULL,
	Descricao		    varchar(200)      NOT NULL,
	Orden				numeric(10, 0)    NOT NULL,
    IndAtivo            numeric(10, 0)    NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
	CodigoPai			numeric(10, 0)	  NULL,
    CONSTRAINT PK_TBT_LISTA_GENERICA PRIMARY KEY (Codigo,CodTabela)
);
CREATE TABLE IF NOT EXISTS SYNC_LISTA_GENERICA(
	Codigo              numeric(10, 0)    NOT NULL,		
    CodTabela			varchar(200)      NOT NULL,
	Descricao		    varchar(200)      NOT NULL,
	Orden			numeric(10, 0)    NOT NULL,
    IndAtivo            numeric(10, 0)    NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
	CodigoPai			numeric(10, 0)	  NULL,
    CONSTRAINT PK_SYNC_LISTA_GENERICA PRIMARY KEY (Codigo,CodTabela)
);
CREATE INDEX IF NOT EXISTS IDX_TBT_MODELO_CodProdutoFoto ON TBT_MODELO(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_PRODUTO_CodProdutoFoto ON TBT_PRODUTO(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_FOTO_PRODUTO_CodProdutoFoto ON TBT_FOTO_PRODUTO(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_FOTO_PRODUTO_MINI_CodProdutoFoto ON TBT_FOTO_PRODUTO_MINI(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_FOTO_PRODUTO_EXTRA_CodProdutoFoto ON TBT_FOTO_PRODUTO_EXTRA(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_FOTO_PRODUTO_EXTRA_CodProduto ON TBT_FOTO_PRODUTO_EXTRA(CodProduto);
CREATE INDEX IF NOT EXISTS IDX_TBT_FOTO_MARCA_CodProdutoFoto ON TBT_FOTO_PRODUTO(CodProdutoFoto);
CREATE INDEX IF NOT EXISTS IDX_TBT_CLIENTE_CodGrupoCliente ON TBT_CLIENTE(CodGrupoCliente);
CREATE INDEX IF NOT EXISTS IDX_TBT_CLIENTE_CodPessoaCliente ON TBT_CLIENTE (CodPessoaCliente);
CREATE INDEX IF NOT EXISTS IDX_TBT_CLIENTE_CodSituacaoCliente ON TBT_CLIENTE (CodSituacaoCliente);
CREATE INDEX IF NOT EXISTS IDX_TBT_ENDERECO_CLIENTE_CodPessoaCliente ON TBT_ENDERECO_CLIENTE(CodPessoaCliente);
CREATE INDEX IF NOT EXISTS IDX_TBT_MARCA_CLIENTE_CodMarca ON TBT_MARCA_CLIENTE (CodMarca);
CREATE INDEX IF NOT EXISTS IDX_TBT_MARCA_CLIENTE_CodPessoaCliente ON TBT_MARCA_CLIENTE (CodPessoaCliente);
CREATE INDEX IF NOT EXISTS IDX_TBT_MARCA_CLIENTE_CodPessoaRepresentante ON TBT_MARCA_CLIENTE (CodPessoaRepresentante);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_TABELA_PRECO_CodProduto ON TBT_ITEM_TABELA_PRECO (CodProduto);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_PRONTA_ENTREGA_CodProduto ON TBT_ITEM_PRONTA_ENTREGA (CodProduto);
CREATE TABLE IF NOT EXISTS TBT_KIT(
    CodProduto          varchar(18)     NOT NULL,
	CodKit				varchar(200)	NOT NULL,
	Qtd                 numeric(10,0)	NULL,
	Grade				varchar(200)	NULL,
	Obrigatorio			varchar(200)	NULL,
	IndAtivo            int             NULL,
    ID                  bigint          NULL,
    DataParaTransferencia    datetime       NULL,
    CtrlDataOperacao    datetime        NULL, Desconto NUMERIC(10,2), Acrescimo NUMERIC(10,2),
    CONSTRAINT PK_TBT_KIT PRIMARY KEY (ID)
);
CREATE TABLE IF NOT EXISTS SYNC_KIT(
    CodProduto          varchar(18)     NOT NULL,
	CodKit				varchar(200)	NOT NULL,
	Qtd                 numeric(10,0)	NULL,
	Grade				varchar(200)	NULL,
	Obrigatorio			varchar(200)	NULL,
	IndAtivo            int             NULL,
    ID                  bigint          NULL,
    DataParaTransferencia    datetime       NULL,
    CtrlDataOperacao    datetime        NULL, Desconto NUMERIC(10,2), Acrescimo NUMERIC(10,2),
    CONSTRAINT PK_SYNC_KIT PRIMARY KEY (ID)
);
CREATE INDEX IF NOT EXISTS IDX_TBT_KIT_CodKit ON TBT_KIT (CodKit);
CREATE INDEX IF NOT EXISTS IDX_TBT_KIT_CodProduto ON TBT_KIT (CodProduto);
CREATE TABLE IF NOT EXISTS TBT_PRODUTO_RELACIONADO(
	CodProduto 				varchar(40) 	NOT NULL,
	CodProdutoRelacionado 	varchar(40) 	NOT NULL,
	CtrlDataOperacao 		datetime 		NULL,
	ID 						numeric(12, 0)  NULL,
CONSTRAINT PK_TBT_PRODUTO_RELACIONADO PRIMARY KEY (CodProduto,CodProdutoRelacionado));
CREATE TABLE IF NOT EXISTS SYNC_PRODUTO_RELACIONADO(
	CodProduto 				varchar(40) 	NOT NULL,
	CodProdutoRelacionado 	varchar(40) 	NOT NULL,
	CtrlDataOperacao 		datetime 		NULL,
	ID 						numeric(12, 0) 	NULL,
CONSTRAINT PK_SYNC_PRODUTO_RELACIONADO PRIMARY KEY (CodProduto,CodProdutoRelacionado));
CREATE TABLE IF NOT EXISTS TBT_TABELA_PRECO_COND_PGTO(
	CodTabelaPreco			varchar(10)		NOT NULL,
	CodCondicaoPagamento	varchar(100)	NOT NULL,
	ID						numeric(13, 0)	NOT NULL,
	CtrlDataOperacao		datetime		NULL, Custom1 VARCHAR(50),
CONSTRAINT PK_TBT_TABELA_PRECO_COND_PGTO PRIMARY KEY (CodTabelaPreco, CodCondicaoPagamento));
CREATE TABLE IF NOT EXISTS SYNC_TABELA_PRECO_COND_PGTO(
	CodTabelaPreco			varchar(10)		NOT NULL,
	CodCondicaoPagamento	varchar(100)	NOT NULL,
	ID						numeric(13, 0)	NOT NULL,
	CtrlDataOperacao		datetime		NULL, Custom1 VARCHAR(50),
CONSTRAINT PK_SYNC_TABELA_PRECO_COND_PGTO PRIMARY KEY (CodTabelaPreco, CodCondicaoPagamento));
CREATE TABLE IF NOT EXISTS TBT_TIPO_FEEDBACK(
    CodTipoFeedback	  varchar(200)       NOT NULL,
	Descricao     varchar(200)       NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_PRAZO PRIMARY KEY (CodTipoFeedback)
);
CREATE TABLE IF NOT EXISTS SYNC_TIPO_FEEDBACK(
    DiasPrazoMedio	  varchar(200)       NOT NULL,
	Descricao     varchar(200)       NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
    CONSTRAINT PK_TBT_PRAZO PRIMARY KEY (DiasPrazoMedio)
);
CREATE TABLE IF NOT EXISTS TBT_FEEDBACK_CLIENTE(
    CodTipoFeedback varchar(20)       NOT NULL,
    CodPessoaCliente varchar(20)       NOT NULL, 
    CodPessoaRepresentante varchar(20) NOT NULL,  
    Observacao varchar(200)       NULL,  
    ID          numeric(10, 0)    NULL,
	CtrlDataOperacao    datetime          NULL
);
CREATE TABLE IF NOT EXISTS SYNC_TBT_FEEDBACK_CLIENTE(
    CodTipoFeedback varchar(20)       NOT NULL,
    CodPessoaCliente varchar(20)       NOT NULL, 
    CodPessoaRepresentante varchar(20) NOT NULL,  
    Observacao varchar(200)       NULL,  
    ID         numeric(10, 0)     NULL,
	CtrlDataOperacao    datetime          NULL
);
CREATE TABLE IF NOT EXISTS TBT_IDIOMA(
CodIdioma int(5) not null PRIMARY KEY,
Idioma varchar(20),
Culture varchar(5),
IndAtivo int(1) not null,
Imagem Blob,
CtrlDataOperacao datetime,
ID

);
CREATE TABLE IF NOT EXISTS SYNC_IDIOMA(
CodIdioma int(5) not null PRIMARY KEY,
Idioma varchar(20),
Culture varchar(5),
IndAtivo int(1) not null,
Imagem Blob,
CtrlDataOperacao datetime,
ID
);
CREATE TABLE IF NOT EXISTS TBT_REPORT_GRUPO(
	CodColecao varchar(50) NOT NULL,
	Colecao varchar(200) NOT NULL,
	CodCategoria varchar(50) NOT NULL,
	Categoria varchar(200) NOT NULL,
	CodSegmento varchar(50) NOT NULL,
	Segmento varchar(200) NOT NULL,
	Codigo varchar(200) NULL,
	Descricao varchar(200) NULL,
	Preco numeric(10, 2) NULL,
	Faturamento varchar(1) NOT NULL,
	Segmentacao varchar(1) NOT NULL,
	Composicao varchar(400) NULL,
	Novo numeric(2, 0) NULL,
	NovaCor numeric(2, 0) NULL,
	NumeracaoInicial varchar(20) NULL,
	NumeracaoFinal varchar(20) NULL,
	CtrlDataOperacao datetime NOT NULL,
	TipoLayoutImpressao varchar(200) NULL,
	ID number(15, 0)  NOT NULL,
	CodMarca varchar(20) NULL
, Referencia varchar(200), OrdGenero number(1,0), DescricaoCompleta varchar(4000), TipoProduto varchar(50), OrdemCategoria numeric(8,0), OrdProduto numeric(8,0));
CREATE TABLE IF NOT EXISTS SYNC_REPORT_GRUPO(
	CodColecao varchar(50) NOT NULL,
	Colecao varchar(200) NOT NULL,
	CodCategoria varchar(50) NOT NULL,
	Categoria varchar(200) NOT NULL,
	CodSegmento varchar(50) NOT NULL,
	Segmento varchar(200) NOT NULL,
	Codigo varchar(200) NULL,
	Descricao varchar(200) NULL,
	Preco numeric(10, 2) NULL,
	Faturamento varchar(1) NOT NULL,
	Segmentacao varchar(1) NOT NULL,
	Composicao varchar(400) NULL,
	Novo numeric(2, 0) NULL,
	NovaCor numeric(2, 0) NULL,
	NumeracaoInicial varchar(20) NULL,
	NumeracaoFinal varchar(20) NULL,
	CtrlDataOperacao datetime NOT NULL,
	TipoLayoutImpressao varchar(200) NULL,
	ID number(15, 0)  NOT NULL,
	CodMarca varchar(20) NULL
, Referencia varchar(200), OrdGenero number(1,0), DescricaoCompleta varchar(4000), TipoProduto varchar(50), OrdemCategoria numeric(8,0), OrdProduto numeric(8,0));
CREATE TABLE IF NOT EXISTS TBT_REPORT_GRUPO_ITEM(
	Codigo varchar(200) NULL,
	Referencia varchar(200) NULL,
	CodProduto varchar(100) NOT NULL,
	CodCor varchar(200) NULL,
	CorTraduzida varchar(200) NULL,
	CodColecao varchar(50) NOT NULL,
	CodSegmento varchar(50) NOT NULL,
	CodCategoria varchar(50) NOT NULL,
	CodGenero varchar(50) NOT NULL,
	Genero varchar(200) NOT NULL,
	DescricaoGrade varchar(200) NULL,
	TamanhoInicial varchar(20) NULL,
	TamanhoFinal varchar(20) NULL,
	IndNovaCor numeric(2, 0) NULL,
	CtrlDataOperacao datetime NULL,
	ID int NOT NULL,
	CodMarca varchar(20) NULL,
	ComposicaoSolado varchar(200) NULL,
	ComposicaoCabedal varchar(200) NULL,
	Composicao varchar(200) NULL,
	Descricao varchar(200) NULL
, IndSeq number(1,0), IndPrincipal number(1,0), IndImprimeCatalogo number(1,0), DescricaoCompleta varchar(4000));
CREATE TABLE IF NOT EXISTS SYNC_REPORT_GRUPO_ITEM(
	Codigo varchar(200) NULL,
	Referencia varchar(200) NULL,
	CodProduto varchar(100) NOT NULL,
	CodCor varchar(200) NULL,
	CorTraduzida varchar(200) NULL,
	CodColecao varchar(50) NOT NULL,
	CodSegmento varchar(50) NOT NULL,
	CodCategoria varchar(50) NOT NULL,
	CodGenero varchar(50) NOT NULL,
	Genero varchar(200) NOT NULL,
	DescricaoGrade varchar(200) NULL,
	TamanhoInicial varchar(20) NULL,
	TamanhoFinal varchar(20) NULL,
	IndNovaCor numeric(2, 0) NULL,
	CtrlDataOperacao datetime NULL,
	ID int NOT NULL,
	CodMarca varchar(20) NULL,
	ComposicaoSolado varchar(200) NULL,
	ComposicaoCabedal varchar(200) NULL,
	Composicao varchar(200) NULL,
	Descricao varchar(200) NULL
, IndSeq number(1,0), IndPrincipal number(1,0), IndImprimeCatalogo number(1,0), DescricaoCompleta varchar(4000));
CREATE INDEX IF NOT EXISTS IDX_REPORT_GRUPO_ITEM ON TBT_REPORT_GRUPO_ITEM (CODIGO);
CREATE INDEX IF NOT EXISTS IDX_FOTO_PRODUTO_MARCA ON TBT_FOTO_PRODUTO (CodProduto,CodMarca);
CREATE TABLE IF NOT EXISTS TBT_PARAMETRO_MARCA(
    CodMarca	  varchar(15)       NOT NULL,
	CodParametro     varchar(20)    NOT NULL,
	Valor varchar (100) NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL,
	CONSTRAINT PK_TBT_PARAMETRO_MARCA PRIMARY KEY (CodMarca, CodParametro)
);
CREATE TABLE IF NOT EXISTS SYNC_PARAMETRO_MARCA(
    CodMarca	  varchar(15)       NOT NULL,
	CodParametro     varchar(20)    NOT NULL,
	Valor varchar (100) NULL,
    ID                  numeric(10, 0)    NULL,
    CtrlDataOperacao    datetime          NULL

);
CREATE TABLE IF NOT EXISTS TBT_ITEM_PRONTA_ENTREGA_APRESENTACAO (
	CodItemProntaEntrega    varchar(50)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    Quantidade              numeric(38, 5)    NULL,
    CodDeposito             varchar(20)       NULL,
    CodFabrica              varchar(20)       NULL,
    DataDisponibilidade     datetime          NULL,
    Estabelecimento         varchar(150)      NULL,
    Agrupador               varchar(150)      NULL,
    IDExterno               numeric(10, 0)    NULL,
    ID                      numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CodBarra                VARCHAR(200)      NULL,
    Cor                     varchar(200)      NULL,
    Site                    varchar(200)      NULL,
    Configuracao            varchar(200)      NULL,
    Localizacao             varchar(200)      NULL,
    NumeroItem              varchar(200)      NULL,
    CONSTRAINT PK_TBT_ITEM_PRONTA_ENTREGA PRIMARY KEY (CodItemProntaEntrega)
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_PRONTA_ENTREGA_APRESENTACAO(
	CodItemProntaEntrega    varchar(50)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    Quantidade              numeric(38, 5)    NULL,
    CodDeposito             varchar(20)       NULL,
    CodFabrica              varchar(20)       NULL,
    DataDisponibilidade     datetime          NULL,
    Estabelecimento         varchar(150)      NULL,
    Agrupador               varchar(150)      NULL,
    IDExterno               numeric(10, 0)    NULL,
    ID                      numeric(10, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    CodBarra                VARCHAR(200)      NULL,
    Cor                     varchar(200)      NULL,
    Site                    varchar(200)      NULL,
    Configuracao            varchar(200)      NULL,
    Localizacao             varchar(200)      NULL,
    NumeroItem              varchar(200)      NULL,
    CONSTRAINT PK_TBT_ITEM_PRONTA_ENTREGA PRIMARY KEY (CodItemProntaEntrega)
);
CREATE TABLE IF NOT EXISTS TBT_NIVEL_DESCONTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoaCliente    varchar(200)	NOT NULL,
	Desconto			numeric(10,4)	NOT NULL,
	IndAtivo             int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_DESCONTO PRIMARY KEY (CodNivel,CodAtributo,Desconto,CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS SYNC_NIVEL_DESCONTO(
    CodNivel            varchar(18)     NOT NULL,
	CodAtributo			varchar(200)	NOT NULL,
	CodPessoaCliente    varchar(200)	NOT NULL,
	Desconto			numeric(10,4)	NOT NULL,
	IndAtivo             int            NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_DESCONTO PRIMARY KEY (CodNivel,CodAtributo,Desconto,CodPessoaCliente)
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_SORTIDO(
    CodUsuario              numeric(10, 0)  NOT NULL,
	CodProduto 				varchar(200) 	NOT NULL,
	CtrlDataOperacao 		datetime 		NULL,
CONSTRAINT PK_TBT_ITEM_SORTIDO PRIMARY KEY (CodUsuario, CodProduto));
CREATE TABLE IF NOT EXISTS TBT_FOTO_RELATORIO 
(
    CodMarca   varchar(30) NOT NULL,
    CodColecao varchar(200) NULL,
    Imagem          BLOB,
    Tipo   varchar(400) NULL,
    Codigo varchar(400) NULL,
    Ordem  numeric(10,0) NULL,
    IndAtivo  numeric(2,0) NULL,
    CtrlDataOperacao datetime NULL,
	Status numeric(10,0),
    ID numeric(12, 0)  NULL,
    PRIMARY KEY (ID)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_RELATORIO 
(
    CodMarca   varchar(30) NOT NULL,
    CodColecao varchar(200) NULL,
    Imagem          BLOB,
    Tipo   varchar(400) NULL,
    Codigo varchar(400) NULL,
    Ordem  numeric(10,0) NULL,
    IndAtivo  numeric(2,0) NULL,
    CtrlDataOperacao datetime NULL,
	Status numeric(10,0),
    ID numeric(12, 0)  NULL,
    PRIMARY KEY (ID)
);
CREATE TABLE IF NOT EXISTS TBT_PRODUTO_CATALOGO_EXCLUSAO(
    CodProduto          varchar(200)    NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_TBT_NIVEL_CLIENTE PRIMARY KEY (CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_PRODUTO_CATALOGO_EXCLUSAO(
    CodProduto          varchar(200)    NOT NULL,
    ID                  bigint          NULL,
    CtrlDataOperacao    datetime        NULL,
    CONSTRAINT PK_SYNC_NIVEL_CLIENTE PRIMARY KEY (CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_VALOR_MINIMO_REGIAO (
	Regiao VARCHAR(100) NOT NULL,
	UF VARCHAR(5) NOT NULL,
	ValorMinimo NUMERIC(17,2) NULL,
	ID NUMERIC(12,0) NOT NULL,
	CtrlDataOperacao DATETIME NULL,
	CONSTRAINT PK_VALMINREGIAO PRIMARY KEY (Regiao,UF)
);
CREATE TABLE IF NOT EXISTS SYNC_VALOR_MINIMO_REGIAO (
	Regiao VARCHAR(100) NOT NULL,
	UF VARCHAR(5) NOT NULL,
	ValorMinimo NUMERIC(17,2) NULL,
	ID NUMERIC(12,0) NOT NULL,
	CtrlDataOperacao DATETIME NULL,
	CONSTRAINT PK_VALMINREGIAO PRIMARY KEY (Regiao,UF)
);
CREATE TABLE IF NOT EXISTS TBT_SEGMENTO (
	CodSegmento varchar(50) NOT NULL,
	Descricao varchar(100) NOT NULL,
	PercentualDesconto numeric(10, 2) NULL,	
	CtrlDataOperacao datetime NULL,
	ID numeric(12, 0) NULL,
	CONSTRAINT PK_TBT_SEG_DESC_CLI PRIMARY KEY (CodSegmento)
);
CREATE TABLE IF NOT EXISTS SYNC_SEGMENTO (
	CodSegmento varchar(50) NOT NULL,
	Descricao varchar(100) NOT NULL,
	PercentualDesconto numeric(10, 2) NULL,	
	CtrlDataOperacao datetime NULL,
	ID numeric(12, 0) NULL,
	CONSTRAINT PK_SYNC_SEG_DESC_CLI PRIMARY KEY (CodSegmento)
);
CREATE TABLE IF NOT EXISTS TBT_COEFICIENTE (
	Tipo VARCHAR(50) NOT NULL,
	Codigo VARCHAR(50) NOT NULL,
	Descricao VARCHAR(200) NULL,
	Coeficiente NUMERIC(10,2) NULL,
	ID numeric(12, 0) NOT NULL,
	CtrlDataOperacao DATETIME NULL, Personagem VARCHAR(200),
	CONSTRAINT PK_TBT_COEFICIENTE PRIMARY KEY (Tipo, Codigo)
);
CREATE TABLE IF NOT EXISTS SYNC_COEFICIENTE (
	Tipo VARCHAR(50) NOT NULL,
	Codigo VARCHAR(50) NOT NULL,
	Descricao VARCHAR(200) NULL,
	Coeficiente NUMERIC(10,2) NULL,
	ID numeric(12, 0) NOT NULL,
	CtrlDataOperacao DATETIME NULL, Personagem VARCHAR(200),
	CONSTRAINT PK_SYNC_COEFICIENTE PRIMARY KEY (Tipo, Codigo)
);
CREATE TABLE IF NOT EXISTS TBT_COEFICIENTE_PERSONAGEM (
	Tipo VARCHAR(50) NOT NULL,
	Codigo VARCHAR(50) NOT NULL,
	Personagem VARCHAR(100) NOT NULL,
	Descricao VARCHAR(200) NULL,
	Coeficiente NUMERIC(10,2) NULL,
	ID numeric(12, 0)  NULL,
	CtrlDataOperacao DATETIME NULL,
	CONSTRAINT PK_TBT_COEF_PERSONA PRIMARY KEY (Tipo, Codigo, Personagem)
);
CREATE TABLE IF NOT EXISTS SYNC_COEFICIENTE_PERSONAGEM (
	Tipo VARCHAR(50) NOT NULL,
	Codigo VARCHAR(50) NOT NULL,
	Personagem VARCHAR(100) NOT NULL,
	Descricao VARCHAR(200) NULL,
	Coeficiente NUMERIC(10,2) NULL,
	ID numeric(12, 0)  NULL,
	CtrlDataOperacao DATETIME NULL,
	CONSTRAINT PK_SYNC_COEF_PERSONA PRIMARY KEY (Tipo, Codigo, Personagem)
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_PEDIDO (
    CodPedido               varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    CodColecao              varchar(20)       NULL,
    CodLancamento           varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    QtdTotal                numeric(38, 5)    NULL,
    QtdFaturada             numeric(38, 5)    NULL,
    ValorUnitario           numeric(15, 2)    NULL,
    ValorUnitarioLiquido    numeric(15, 2)    NULL,
    ValorTotal              numeric(38, 6)    NULL,
    CodEmpresa              varchar(4)        NULL,
    CodFilial               varchar(4)        NULL,
    SerieNF                 varchar(6)        NULL,
    NumeroNF                varchar(15)       NULL,
    PercentualDesconto      numeric(5, 2)     NULL,
    PerDs1                  numeric(5, 2)     NULL,
    PerDs2                  numeric(5, 2)     NULL,
    PerDs3                  numeric(5, 2)     NULL,
    PerDs4                  numeric(5, 2)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    UnidadeMedida           varchar(20)       NULL,
    Cor                     varchar(10)       NULL,
    AnoPedido               varchar(5)        NULL,
    ValorAlterado           varchar(2)        NULL,
    CodClassificacaoItem    varchar(10)       NULL,
    Excluido                int               NULL,
    FatorKit                NUMERIC (10, 0)   NULL,
    CodKit                  VARCHAR (200)     NULL,
    QtdSolicitada           numeric (10, 0)   NULL,
    QtdDisponivel           numeric (10, 0)   NULL, CodDeposito VARCHAR(50),
    CONSTRAINT PK_TBT_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodProduto)
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_PEDIDO (
    CodPedido               varchar(30)       NOT NULL,
    CodItemPedido           varchar(30)       NOT NULL,
    CodProduto              varchar(100)      NOT NULL,
    CodGrade                varchar(20)       NULL,
    CodColecao              varchar(20)       NULL,
    CodLancamento           varchar(20)       NULL,
    QtdCaixa                numeric(38, 6)    NULL,
    QtdTotal                numeric(38, 5)    NULL,
    QtdFaturada             numeric(38, 5)    NULL,
    ValorUnitario           numeric(15, 2)    NULL,
    ValorUnitarioLiquido    numeric(15, 2)    NULL,
    ValorTotal              numeric(38, 6)    NULL,
    CodEmpresa              varchar(4)        NULL,
    CodFilial               varchar(4)        NULL,
    SerieNF                 varchar(6)        NULL,
    NumeroNF                varchar(15)       NULL,
    PercentualDesconto      numeric(5, 2)     NULL,
    PerDs1                  numeric(5, 2)     NULL,
    PerDs2                  numeric(5, 2)     NULL,
    PerDs3                  numeric(5, 2)     NULL,
    PerDs4                  numeric(5, 2)     NULL,
    ID                      numeric(12, 0)    NULL,
    CtrlDataOperacao        datetime          NULL,
    UnidadeMedida           varchar(20)       NULL,
    Cor                     varchar(10)       NULL,
    AnoPedido               varchar(5)        NULL,
    ValorAlterado           varchar(2)        NULL,
    CodClassificacaoItem    varchar(10)       NULL,
    Excluido                int               NULL,
    FatorKit                NUMERIC (10, 0)   NULL,
    CodKit                  VARCHAR (200)     NULL,
    QtdSolicitada           numeric (10, 0)   NULL,
    QtdDisponivel           numeric (10, 0)   NULL, CodDeposito VARCHAR(50),
    CONSTRAINT PK_SYNC2_ITEM_PEDIDO PRIMARY KEY (CodPedido, CodItemPedido, CodProduto)
);
CREATE TABLE IF NOT EXISTS TBT_POLITICA_COMERCIAL(
    CodPoliticaComercial varchar(50)  NOT NULL,
	Descricao			 VARCHAR(200) NULL,
	PrazoAdicional       VARCHAR(30)  NULL,
	InicioFaturamento	 DATETIME	  NULL,
	FimFaturamento		 DATETIME	  NULL,
    ID                   NUMERIC(12, 0) NULL,
    CtrlDataOperacao     DATETIME     NULL,
	PrazoTotal			 VARCHAR(30) NULL, CodCondicaoPagamento varchar(100), CodCondicaoPagamentoDestino varchar(100), DataInicioDigitacao Date, DataFimDigitacao Date,
    CONSTRAINT PK_TBT_POLITICA PRIMARY KEY (CodPoliticaComercial)
);
CREATE TABLE IF NOT EXISTS SYNC_POLITICA_COMERCIAL(
    CodPoliticaComercial varchar(50)  NOT NULL,
	Descricao			 VARCHAR(200) NULL,
	PrazoAdicional       VARCHAR(30)  NULL,
	InicioFaturamento	 DATETIME	  NULL,
	FimFaturamento		 DATETIME	  NULL,
    ID                   NUMERIC(12, 0) NULL,
    CtrlDataOperacao     DATETIME     NULL,
	PrazoTotal			 VARCHAR(30) NULL, CodCondicaoPagamento varchar(100), CodCondicaoPagamentoDestino varchar(100), DataInicioDigitacao Date, DataFimDigitacao Date,
    CONSTRAINT PK_TBT_POLITICA_SYNC PRIMARY KEY (CodPoliticaComercial)
);
CREATE TABLE IF NOT EXISTS TBT_POLITICA_COMERCIAL_NIVEIS(
	CodPoliticaComercial varchar(50)  NOT NULL,
	CodNivel			 VARCHAR(50)  NOT NULL,
	CodAtributo			VARCHAR(50)	NOT NULL,
    ID                   NUMERIC(12, 0) NULL,
    CtrlDataOperacao     DATETIME     NULL,
    CONSTRAINT PK_TBT_POL_NIVEL PRIMARY KEY (CodPoliticaComercial, CodNivel, CodAtributo)
);
CREATE TABLE IF NOT EXISTS SYNC_POLITICA_COMERCIAL_NIVEIS(
    CodPoliticaComercial varchar(50)  NOT NULL,
	CodNivel			 varchar(50)  NOT NULL,
	CodAtributo			varchar(50)	NOT NULL,
    ID                   NUMERIC(12, 0) NULL,
    CtrlDataOperacao     DATETIME     NULL,
    CONSTRAINT PK_SYNC_TBT_POL_NIVEL PRIMARY KEY (CodPoliticaComercial, CodNivel, CodAtributo)
);
CREATE TABLE IF NOT EXISTS TBT_REPRESENTANTE_PREPOSTO(
    CodPessoaPreposto	 varchar(50)  NOT NULL,
	CodPessoaRepresentante	varchar(50)  NOT NULL,
    ID                   NUMERIC(12, 0) NULL
);
CREATE TABLE IF NOT EXISTS SYNC_REPRESENTANTE_PREPOSTO(
    CodPessoaPreposto	 varchar(50)  NOT NULL,
	CodPessoaRepresentante	varchar(50)  NOT NULL,
    ID                   NUMERIC(12, 0) NULL
);
CREATE TABLE IF NOT EXISTS TBT_FOTO_PRODUTO_EXTRA_CONTROLE(
    CodProdutoFoto	 varchar(100)  NOT NULL,
	ID  numeric(12, 0) NOT NULL,
	CtrlDataOperacao datetime NULL,
	PRIMARY KEY (ID)
);
CREATE TABLE IF NOT EXISTS SYNC_FOTO_PRODUTO_EXTRA_CONTROLE(
   CodProdutoFoto	 varchar(100)  NOT NULL,
	ID  numeric(12, 0) NOT NULL,
	CtrlDataOperacao datetime NULL,
	PRIMARY KEY (ID)
);
CREATE TABLE IF NOT EXISTS TBT_LINHA
    (	
   	CodMarca VARCHAR(15) NOT NULL, 
	CodLinha VARCHAR(10) NOT NULL, 
	Descricao VARCHAR(30), 
	DataLimite DATETIME, 
	ID numeric(12,0) NULL , 
	CtrlDataOperacao DATETIME, 
	CodFabrica VARCHAR(20), 
	CodAgrupamentoLinha NUMERIC(4,0), 
	CONSTRAINT ITLINHA1 PRIMARY KEY (CodMarca, CodLinha)
	);
CREATE TABLE IF NOT EXISTS SYNC_LINHA
    (	
   	CodMarca VARCHAR(15) NOT NULL, 
	CodLinha VARCHAR(10) NOT NULL, 
	Descricao VARCHAR(30), 
	DataLimite DATETIME, 
	ID numeric(12,0) NULL , 
	CtrlDataOperacao DATETIME, 
	CodFabrica VARCHAR(20), 
	CodAgrupamentoLinha NUMERIC(4,0), 
	CONSTRAINT SYNC_ITLINHA1 PRIMARY KEY (CodMarca, CodLinha)
	);
CREATE TABLE IF NOT EXISTS TBT_PESSOA_CD (
    CodPessoa        VARCHAR (20) NOT NULL,
    CodFabrica       VARCHAR (20) NOT NULL,
    IndAtivo         NUMBER (1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12),
    CONSTRAINT PK_TBT_PESSOA_CD PRIMARY KEY (CodPessoa, CodFabrica)
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA_CD (
    CodPessoa        VARCHAR (20) NOT NULL,
    CodFabrica       VARCHAR (20) NOT NULL,
    IndAtivo         NUMBER (1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12),
    CONSTRAINT PK_SYNC_PESSOA_CD PRIMARY KEY (CodPessoa, CodFabrica)
);
CREATE TABLE IF NOT EXISTS TBT_PRODUTO_NIVEL1 (
    CodNivel1        VARCHAR (10) NOT NULL,
    CodProduto       VARCHAR (20) NOT NULL,
    CtrlDataOperacao DATETIME,
    ID               NUMBER (12),
    CONSTRAINT PK_PRODUTO_NIVEL1 PRIMARY KEY (
        CodNivel1,
        CodProduto
    )
);
CREATE TABLE IF NOT EXISTS SYNC_PRODUTO_NIVEL1 (
    CodNivel1        VARCHAR (10) NOT NULL,
    CodProduto       VARCHAR (20) NOT NULL,
    CtrlDataOperacao DATETIME,
    ID               NUMBER (12),
    CONSTRAINT PK_S_PRODUTO_NIVEL1 PRIMARY KEY (
        CodNivel1,
        CodProduto
    )
);
CREATE TABLE IF NOT EXISTS TBT_PESSOA_TIPO_PEDIDO (
    CodTipoPedido    VARCHAR (10) NOT NULL,
    CodPessoa        VARCHAR (20) NOT NULL,
    ID               INT           NULL,
    CtrlDataOperacao DATETIME,
    CONSTRAINT PK_PES_TIPO_PEDIDO PRIMARY KEY (
        CodTipoPedido,
        CodPessoa
    )
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA_TIPO_PEDIDO (
    CodTipoPedido    VARCHAR (10) NOT NULL,
    CodPessoa        VARCHAR (20) NOT NULL,
    ID               INT           NULL,
    CtrlDataOperacao DATETIME,
    CONSTRAINT PK_S_PES_TIPO_PEDIDO PRIMARY KEY (
        CodTipoPedido,
        CodPessoa
    )
);
CREATE TABLE IF NOT EXISTS TBT_LINHA_TIPO_PEDIDO (
    CODTIPOPEDIDO    VARCHAR2 (10) NOT NULL,
    CODMARCA         VARCHAR2 (8)  NOT NULL,
    CODLINHA         VARCHAR2 (8)  NOT NULL,
    DATAMINIMA       DATETIME       NULL,
    DATAMAXIMA       DATETIME       NULL,
    CTRLOPERACAO     VARCHAR2 (1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12)    NULL,
    CONSTRAINT PK_LINHA_TIPO_PEDIDO PRIMARY KEY (
        CODTIPOPEDIDO,
        CODMARCA,
        CODLINHA
    )
);
CREATE TABLE IF NOT EXISTS SYNC_LINHA_TIPO_PEDIDO (
    CODTIPOPEDIDO    VARCHAR2 (10) NOT NULL,
    CODMARCA         VARCHAR2 (8)  NOT NULL,
    CODLINHA         VARCHAR2 (8)  NOT NULL,
    DATAMINIMA       DATETIME       NULL,
    DATAMAXIMA       DATETIME       NULL,
    CTRLOPERACAO     VARCHAR2 (1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12)    NULL,
    CONSTRAINT PK_S_LINHA_TIPO_PEDIDO PRIMARY KEY (
        CODTIPOPEDIDO,
        CODMARCA,
        CODLINHA
    )
);
CREATE TABLE IF NOT EXISTS TBT_GRUPO_LINHA_TIPO_PEDIDO (
    CODTIPOPEDIDO       VARCHAR2 (10) NOT NULL,
    CODAGRUPAMENTOLINHA NUMBER (10)   NOT NULL,
    QUANTIDADEMIN       INT           NOT NULL,
    QUANTIDADEMAX       INT           NOT NULL,
    CTRLDATAOPERACAO    DATETIME,
    ID                  NUMBER (12)    NULL,
    VALORMINIMO         NUMBER (10) ,
    CONSTRAINT PK_GRUP_LINHA_TIPO_PED PRIMARY KEY (
        CODTIPOPEDIDO,
        CODAGRUPAMENTOLINHA
    )
);
CREATE TABLE IF NOT EXISTS SYNC_GRUPO_LINHA_TIPO_PEDIDO (
    CODTIPOPEDIDO       VARCHAR2 (10) NOT NULL,
    CODAGRUPAMENTOLINHA NUMBER (10)   NOT NULL,
    QUANTIDADEMIN       INT           NOT NULL,
    QUANTIDADEMAX       INT           NOT NULL,
    CTRLDATAOPERACAO    DATETIME,
    ID                  NUMBER (12)    NULL,
    VALORMINIMO         NUMBER (10) ,
    CONSTRAINT PK_S_GRUP_LINHA_TIPO_PED PRIMARY KEY (
        CODTIPOPEDIDO,
        CODAGRUPAMENTOLINHA
    )
);
CREATE TABLE IF NOT EXISTS TBT_ITEM_CARRINHO_DESC (
    CodCarrinho        VARCHAR (20)    NOT NULL,
    SeqItemPedido      VARCHAR (10)    NOT NULL,
    CodDesconto        NUMERIC (10, 0),
    Acumulador         INT,
    PercentualDesconto NUMERIC (10, 0),
	CtrlDataOperacao DATETIME,
    ID NUMBER(12,0) NULL, 
    CONSTRAINT PK_TEM_CARRINHO_DESC PRIMARY KEY (
        CodCarrinho,
        SeqItemPedido,
        CodDesconto
    )
);
CREATE TABLE IF NOT EXISTS SYNC_ITEM_CARRINHO_DESC (
    CodCarrinho        VARCHAR (20)    NOT NULL,
    SeqItemPedido      VARCHAR (10)    NOT NULL,
    CodDesconto        NUMERIC (10, 0),
    Acumulador         INT,
    PercentualDesconto NUMERIC (10, 0),
	CtrlDataOperacao DATETIME,
    ID NUMBER(12,0) NULL, 
    CONSTRAINT PK_S_TEM_CARRINHO_DESC PRIMARY KEY (
        CodCarrinho,
        SeqItemPedido,
        CodDesconto
    )
);
CREATE TABLE IF NOT EXISTS TBT_PARAMETRO_TIPO_PEDIDO (
    CODTIPOPEDIDO    VARCHAR(10)   NOT NULL,
    CODPARAMETRO     VARCHAR(200)  NOT NULL,
    DESCRICAO        VARCHAR(500)  NOT NULL,
    VALOR            VARCHAR(20)   NOT NULL,
    MENSAGEM         VARCHAR(1000),
    ERRO             VARCHAR(1000),
    CTRLOPERACAO     VARCHAR(1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12)     NOT NULL,  
	CONSTRAINT PK_PTP PRIMARY KEY (CODTIPOPEDIDO, CODPARAMETRO)
);
CREATE TABLE IF NOT EXISTS SYNC_PARAMETRO_TIPO_PEDIDO (
    CODTIPOPEDIDO    VARCHAR(10)   NOT NULL,
    CODPARAMETRO     VARCHAR(200)  NOT NULL,
    DESCRICAO        VARCHAR(500)  NOT NULL,
    VALOR            VARCHAR(20)   NOT NULL,
    MENSAGEM         VARCHAR(1000),
    ERRO             VARCHAR(1000),
    CTRLOPERACAO     VARCHAR(1),
    CTRLDATAOPERACAO DATETIME,
    ID               NUMBER (12)     NOT NULL,  
	CONSTRAINT PKSYNC_PTP PRIMARY KEY (CODTIPOPEDIDO, CODPARAMETRO)
);
CREATE TABLE IF NOT EXISTS TBT_MARKUP_ATRIBUTO (
    CODPESSOACLIENTE VARCHAR2 (20)  NOT NULL,
    CODGRUPOCLIENTE  VARCHAR2 (10),
    CODATRIBUTO      VARCHAR2 (200) NOT NULL,
    TIPOATRIBUTO     VARCHAR2 (200) NOT NULL,
    MARKUP           NUMBER (5, 2)  NOT NULL,
    CTRLDATAOPERACAO DATE,
    ID               NUMBER (12)    NOT NULL,
    INDATIVO         NUMBER (1),
    CONSTRAINT PK_MA PRIMARY KEY (CODPESSOACLIENTE, CODATRIBUTO)

);
CREATE TABLE IF NOT EXISTS SYNC_MARKUP_ATRIBUTO (
    CODPESSOACLIENTE VARCHAR2 (20)  NOT NULL,
    CODGRUPOCLIENTE  VARCHAR2 (10),
    CODATRIBUTO      VARCHAR2 (200) NOT NULL,
    TIPOATRIBUTO     VARCHAR2 (200) NOT NULL,
    MARKUP           NUMBER (5, 2)  NOT NULL,
    CTRLDATAOPERACAO DATE,
    ID               NUMBER (12)    NOT NULL,
    INDATIVO         NUMBER (1),
    CONSTRAINT PK_SYNC_MA PRIMARY KEY (CODPESSOACLIENTE, CODATRIBUTO)
);
CREATE TABLE IF NOT EXISTS TBT_MODELO_CARACTERISTICA (
    CodMarca          VARCHAR (15)   NOT NULL,
    CodLinha          VARCHAR (10)   NOT NULL,
    CodModelo         VARCHAR (20)   NOT NULL,
    CodCaracteristica NUMBER (9, 0)  NOT NULL,
    ID                NUMBER (12, 0),
    CtrlDataOperacao  DATETIME (6),
    CONSTRAINT PK_TBT_MODELO_CARACTERISTICA PRIMARY KEY (
        CodMarca,
        CodLinha,
        CodModelo,
        CodCaracteristica
    )
);
CREATE TABLE IF NOT EXISTS SYNC_MODELO_CARACTERISTICA (
    CodMarca          VARCHAR (15)   NOT NULL,
    CodLinha          VARCHAR (10)   NOT NULL,
    CodModelo         VARCHAR (20)   NOT NULL,
    CodCaracteristica NUMBER (9, 0)  NOT NULL,
    ID                NUMBER (12, 0),
    CtrlDataOperacao  DATETIME (6),
    CONSTRAINT PK_SYNC_MODELO_CARACTERISTICA PRIMARY KEY (
        CodMarca,
        CodLinha,
        CodModelo,
        CodCaracteristica
    )
);
CREATE TABLE IF NOT EXISTS TBT_CARACTERISTICA (
    CODCARACTERISTICA     VARCHAR2 (20)   NOT NULL,
    CODTIPOCARACTERISTICA VARCHAR2 (20)   NOT NULL,
    DESCRICAO             VARCHAR2 (2000),
    TITULO                VARCHAR2 (100),
    IMAGEM                BLOB,
    CTRLDATAOPERACAO      DATETIME,
    ID                    NUMBER (12)     NOT NULL,
    INDATIVO              NUMBER (1),
    CodIdioma             VARCHAR2 (10),
    CONSTRAINT PK_CARACTERISTICA PRIMARY KEY (
        CODCARACTERISTICA
    )
);
CREATE TABLE IF NOT EXISTS SYNC_CARACTERISTICA (
    CODCARACTERISTICA     VARCHAR2 (20)   NOT NULL,
    CODTIPOCARACTERISTICA VARCHAR2 (20)   NOT NULL,
    DESCRICAO             VARCHAR2 (2000),
    TITULO                VARCHAR2 (100),
    IMAGEM                BLOB,
    CTRLDATAOPERACAO      DATETIME,
    ID                    NUMBER (12)     NOT NULL,
    INDATIVO              NUMBER (1),
    CodIdioma             VARCHAR2 (10),
    CONSTRAINT PKS_CARACTERISTICA PRIMARY KEY (
        CODCARACTERISTICA
    )
);
CREATE INDEX IF NOT EXISTS IDX_PRODUTO ON TBT_PRODUTO(CodProduto);
CREATE INDEX IF NOT EXISTS IDX_MODELO ON TBT_MODELO(CodModelo);
CREATE INDEX IF NOT EXISTS IDX_CARRINHO ON TBT_CARRINHO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_ITEM_CARRINHO_C ON TBT_ITEM_CARRINHO(CodCarrinho, CodItemCarrinho);
CREATE INDEX IF NOT EXISTS IDX_ITEM_CARRINHO ON TBT_ITEM_CARRINHO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_PEDIDO ON TBT_ITEM_PEDIDO(CodPedido);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_PEDIDO_item ON TBT_ITEM_PEDIDO(CodItemPedido);
CREATE INDEX IF NOT EXISTS IDXPRODUTO_MODELO ON TBT_PRODUTO(CodModelo);
CREATE INDEX IF NOT EXISTS IDX_NIVEL_PROD_PROD ON TBT_NIVEL_PRODUTO(CodProduto);
CREATE INDEX IF NOT EXISTS IDX_CODPESSOA ON TBT_PESSOA(CodPessoa);
CREATE INDEX IF NOT EXISTS IDX_CODPESREP ON TBT_CARRINHO(CodPessoaRepresentante);
CREATE INDEX IF NOT EXISTS IDX_CODSITU ON TBT_CARRINHO(CodSituacaoPedido);
CREATE INDEX IF NOT EXISTS IDX_CODPROD ON TBT_ITEM_CARRINHO(CodProduto);
CREATE INDEX IF NOT EXISTS IDX_CODKIT ON TBT_ITEM_CARRINHO(CodKit);
CREATE INDEX IF NOT EXISTS IDX_QTD ON TBT_ITEM_CARRINHO(QtdTotal);
CREATE INDEX IF NOT EXISTS IDX_PEDEMISSAO ON TBT_PEDIDO(DataEmissao, CodPedido);
CREATE INDEX IF NOT EXISTS IDX_CODEPED2 ON TBT_PEDIDO(CodCarrinho, CodPedido);
CREATE INDEX IF NOT EXISTS IDX_CODEPED ON TBT_PEDIDO(CodPedido);
CREATE INDEX IF NOT EXISTS IDX_REPPED ON TBT_PEDIDO(CodPessoaRepresentante);
CREATE INDEX IF NOT EXISTS IDX_CLIPED ON TBT_PEDIDO(CodPessoaCliente);
CREATE INDEX IF NOT EXISTS IDX_CODEPEDITEM ON TBT_ITEM_PEDIDO(CodPedido);
CREATE INDEX IF NOT EXISTS IDX_CODEPEDITEMGRADE ON TBT_GRADE_ITEM_PEDIDO(CodPedido);
CREATE INDEX IF NOT EXISTS IDX_CODEPEDITEMPROD ON TBT_ITEM_PEDIDO(CodProduto);
CREATE INDEX IF NOT EXISTS IDX_CARGRADECODE ON TBT_GRADE_ITEM_CARRINHO(CodCarrinho, CodItemCarrinho);
CREATE INDEX IF NOT EXISTS IDX_PEDMAECAR ON TBT_CARRINHO(PedidoMae);
CREATE INDEX IF NOT EXISTS IDX_PRONI1_PK ON TBT_PRODUTO_NIVEL1(CodProduto, CodNivel1);
CREATE INDEX IF NOT EXISTS IDX_IPE_Q1 ON TBT_ITEM_TABELA_PRECO(CodProduto, CodTabelaPreco, HabilitaVenda);
CREATE INDEX IF NOT EXISTS IDX_IPE_code ON TBT_ITEM_TABELA_PRECO(CodTabelaPreco);
CREATE INDEX IF NOT EXISTS IDX_IPE_SQ1 ON TBT_ITEM_TABELA_PRECO(CodProduto, HabilitaVendaPE, HabilitaVenda, DataPrecoFim, CodTabelaPreco);
CREATE INDEX IF NOT EXISTS IDX_PTP_Q1 ON TBT_PESSOA_TABELA_PRECO(CodTabelaPreco, CodPessoa);
CREATE INDEX IF NOT EXISTS IDX_MOD_Q1 ON TBT_MODELO(CodLinha);
CREATE INDEX IF NOT EXISTS IDX_LINHA_CODE ON TBT_LINHA(CodLinha);
CREATE INDEX IF NOT EXISTS IDX_FABRICA_CODE ON TBT_LINHA(CodFabrica);
CREATE INDEX IF NOT EXISTS IDX_TP_CODE ON TBT_TABELA_PRECO(CodTabelaPreco, IndAtivo, InicioVigencia, FinalVigencia);
CREATE INDEX IF NOT EXISTS IDX_PROD_ORD ON TBT_PRODUTO(Ranking, CodModelo, CodProduto);
CREATE INDEX IF NOT EXISTS IDX_PROD_PE ON TBT_PRODUTO(CodProduto, IndProntaEntrega);
CREATE INDEX IF NOT EXISTS IDX_PTP1_Q2 ON TBT_PESSOA_TABELA_PRECO(CodPessoa);
CREATE INDEX IF NOT EXISTS IDX_TP_CODE2 ON TBT_TABELA_PRECO(IndAtivo, InicioVigencia, FinalVigencia);
CREATE INDEX IF NOT EXISTS IDX_NP_Q1 ON TBT_NIVEL_PRODUTO(CodProduto, IndAtivo);
CREATE INDEX IF NOT EXISTS IDX_NP_Q2 ON TBT_NIVEL_PRODUTO(CodNivel);
CREATE INDEX IF NOT EXISTS IDX_NA_Q1 ON TBT_NIVEL_ATRIBUTO(CodAtributo, CodNivel);
CREATE INDEX IF NOT EXISTS idx_NACode1 ON TBT_NIVEL_ATRIBUTO(CodNivel);
CREATE INDEX IF NOT EXISTS idx_NACode2 ON TBT_NIVEL_ATRIBUTO(CodNivel, CodAtributo);
CREATE INDEX IF NOT EXISTS idx_ITP_Q3 ON TBT_ITEM_TABELA_PRECO(CodProduto, CodTabelaPreco, HabilitaVendaPE);
CREATE INDEX IF NOT EXISTS idx_IPEFabri ON TBT_ITEM_PRONTA_ENTREGA(CodFabrica);
CREATE INDEX IF NOT EXISTS idx_IPE2 ON TBT_ITEM_PRONTA_ENTREGA(CodProduto, CodFabrica, DataDisponibilidade);
CREATE INDEX IF NOT EXISTS IDX_ITP_PRODUTO_TABELA
ON TBT_ITEM_TABELA_PRECO (CodProduto, CodTabelaPreco);
CREATE INDEX IF NOT EXISTS IDX_NP_PRODUTO
ON TBT_NIVEL_PRODUTO (CodProduto, CodNivel, CodAtributo);
CREATE TABLE IF NOT EXISTS TBT_PESSOA_DEPOSITO_FATURAMENTO ( 
    CodPessoa VARCHAR(200) NOT NULL, 
	CodDeposito VARCHAR(200) NOT NULL, 
	Deposito VARCHAR(200) NOT NULL, 
	CodLocalFaturamento VARCHAR(200) NOT NULL, 
	LocalFaturamento VARCHAR(200) NOT NULL, 
	CtrlDataOperacao  DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_TBT_PESSOA_DEPOSITO_FATURAMENTO PRIMARY KEY (CodPessoa,CodDeposito,CodLocalFaturamento)
);
CREATE TABLE IF NOT EXISTS SYNC_PESSOA_DEPOSITO_FATURAMENTO ( 
    CodPessoa VARCHAR(200) NOT NULL, 
	CodDeposito VARCHAR(200) NOT NULL, 
	Deposito VARCHAR(200) NOT NULL, 
	CodLocalFaturamento VARCHAR(200) NOT NULL, 
	LocalFaturamento VARCHAR(200) NOT NULL, 
	CtrlDataOperacao  DATETIME, 
    ID NUMERIC(12, 0),
	CONSTRAINT PK_SYNC_PESSOA_DEPOSITO_FATURAMENTO PRIMARY KEY (CodPessoa,CodDeposito,CodLocalFaturamento)
);
CREATE TABLE IF NOT EXISTS TBT_HISTORICO_CARRINHO ( 
    CodCarrinho VARCHAR(60) NULL 
);
CREATE TABLE IF NOT EXISTS TBT_CLASSE_RISCO (
    CodClasseRisco   VARCHAR (20)  NOT NULL,
    Descricao        VARCHAR (200) NOT NULL,
    CTRLDATAOPERACAO DATETIME      NULL,
    ID               NUMBER (12)   NOT NULL,
    PermiteDigitacao NUMBER (1)    NULL,
	CONSTRAINT PK_CLASRISCO PRIMARY KEY (CodClasseRisco)
);
CREATE TABLE IF NOT EXISTS SYNC_CLASSE_RISCO (
    CodClasseRisco   VARCHAR (20)  NOT NULL,
    Descricao        VARCHAR (200) NOT NULL,
    CTRLDATAOPERACAO DATETIME      NULL,
    ID               NUMBER (12)   NOT NULL,
    PermiteDigitacao NUMBER (1)    NULL,
	CONSTRAINT PK_SYNC_CLASRISCO PRIMARY KEY (CodClasseRisco)
);
CREATE TABLE IF NOT EXISTS TBT_NOVIDADE (
    CodNovidade        NUMBER         NOT NULL,
    Descricao          VARCHAR (1000) NULL,
    DataInicioVigencia DATETIME       NULL,
    DataFinalVigencia  DATETIME       NULL,
    IndMostrarCliente  NUMBER         NULL,
    CtrlDataOperacao   DATETIME       NULL,
    ID                 INTEGER        NOT NULL,
    IMAGEM             BLOB           NULL,
    CodMarca           VARCHAR (8)    NULL,
    CONSTRAINT PK_NOVIDADE PRIMARY KEY (
        CodNovidade
    )
);
CREATE TABLE IF NOT EXISTS SYNC_NOVIDADE (
    CodNovidade        NUMBER         NOT NULL,
    Descricao          VARCHAR (1000) NULL,
    DataInicioVigencia DATETIME       NULL,
    DataFinalVigencia  DATETIME       NULL,
    IndMostrarCliente  NUMBER         NULL,
    CtrlDataOperacao   DATETIME       NULL,
    ID                 INTEGER        NOT NULL,
    IMAGEM             BLOB           NULL,
    CodMarca           VARCHAR (8)    NULL,
    CONSTRAINT PKS_NOVIDADE PRIMARY KEY (
        CodNovidade
    )
);
CREATE TABLE IF NOT EXISTS TBT_SITUACAO_NOTA_FISCAL (
    CodSituacaoNotaFiscal        VARCHAR (40)         NOT NULL,
    Descricao          VARCHAR (50) NULL,
    CtrlDataOperacao   DATETIME       NULL,
    ID                 INTEGER        NOT NULL,
    CONSTRAINT PK_SITUACAO_NOTA_FISCAL PRIMARY KEY (
        CodSituacaoNotaFiscal
    )
);
CREATE TABLE IF NOT EXISTS SYNC_SITUACAO_NOTA_FISCAL (
    CodSituacaoNotaFiscal        VARCHAR (40)         NOT NULL,
    Descricao          VARCHAR (50) NULL,
    CtrlDataOperacao   DATETIME       NULL,
    ID                 INTEGER        NOT NULL,
    CONSTRAINT PKS_SITUACAO_NOTA_FISCAL PRIMARY KEY (
        CodSituacaoNotaFiscal
    )
);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_CARRINHO_CodCarrinho ON TBT_ITEM_CARRINHO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_CARRINHO_CodProduto_CodDeposito ON TBT_ITEM_CARRINHO(CodProduto, CodDeposito);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_CARRINHO_CodKit_CodDeposito ON TBT_ITEM_CARRINHO(CodKit, CodDeposito);
CREATE INDEX IF NOT EXISTS IDX_TBT_CARRINHO_CodCarrinho ON TBT_CARRINHO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_TBT_CARRINHO_CodSituacaoPedido ON TBT_CARRINHO(CodSituacaoPedido);
CREATE INDEX IF NOT EXISTS IDX_TBT_PEDIDO_CodCarrinho ON TBT_PEDIDO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_TBT_PEDIDO_CodPedido ON TBT_PEDIDO(CodPedido);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_PEDIDO_CodPedido_CodProduto ON TBT_ITEM_PEDIDO(CodPedido, CodProduto);
CREATE INDEX IF NOT EXISTS IDX_TBT_HISTORICO_CARRINHO_CodCarrinho ON TBT_HISTORICO_CARRINHO(CodCarrinho);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_PRONTA_ENTREGA_CodProduto_CodDeposito ON TBT_ITEM_PRONTA_ENTREGA(CodProduto, CodDeposito);
CREATE INDEX IF NOT EXISTS IDX_TBT_ITEM_TABELA_PRECO_CodProduto_CodTabelaPreco ON TBT_ITEM_TABELA_PRECO(CodProduto, CodTabelaPreco);
