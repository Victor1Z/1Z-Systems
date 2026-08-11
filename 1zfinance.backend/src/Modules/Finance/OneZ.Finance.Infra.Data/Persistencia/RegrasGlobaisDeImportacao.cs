using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Infra.Data.Persistencia;

/// <summary>
/// Catálogo de fábrica do "de-para" <c>MEMO</c> → classificação/categoria, semeado em
/// <c>finance.regra_de_importacao</c> com <c>usuario_id</c> nulo.
/// </summary>
/// <remarks>
/// Cobre os padrões de <c>MEMO</c> mais comuns dos bancos brasileiros. Os nomes de categoria são
/// os da árvore padrão de <c>CategoriasPadrao</c>; regra cujo nome não exista na árvore do usuário
/// (porque ele renomeou ou apagou) simplesmente não sugere categoria — ver
/// <c>ClassificadorDeImportacao</c>.
///
/// <b>Faixas de prioridade</b> (maior vence; empate é decidido pelo padrão mais longo, o que faz
/// "UBER EATS" ganhar de "UBER" sem ninguém ajustar número):
/// <list type="table">
///   <item><term>100</term><description>transferência interna — precisa ganhar de qualquer regra de despesa</description></item>
///   <item><term>90</term><description>natureza inequívoca do lançamento (salário, estorno, rendimento)</description></item>
///   <item><term>70</term><description>marca cujo nome contém o de outra marca ("Uber Eats" × "Uber")</description></item>
///   <item><term>60</term><description>marcas em geral</description></item>
///   <item><term>40</term><description>substantivo genérico do ramo ("restaurante", "posto", "farmácia")</description></item>
///   <item><term>20</term><description>prefixo de operação, sem categoria — só nomeia o que aconteceu</description></item>
/// </list>
///
/// <b>Marca sempre acima de substantivo genérico</b>, e é uma faixa separada em vez de confiar no
/// desempate por comprimento. O motivo apareceu num caso real: o MEMO
/// <c>"Compra no débito - iFood *IFD RESTAURANTE"</c> casa <c>IFOOD</c> e <c>RESTAURANTE</c> ao
/// mesmo tempo, e com as duas na mesma faixa o padrão mais longo vencia — classificando um pedido
/// de delivery como refeição em restaurante. O desempate por comprimento continua existindo, mas
/// para o que ele resolve bem: padrões que se contêm ("Uber Eats" e "Uber"), onde o mais longo é
/// de fato o mais específico.
///
/// Regra criada pelo usuário nasce em 500 e ganha de todas: correção dele vale sobre o padrão de
/// fábrica que a motivou.
/// </remarks>
public static class RegrasGlobaisDeImportacao
{
    private const ClassificacaoDeImportacao Despesa = ClassificacaoDeImportacao.Despesa;
    private const ClassificacaoDeImportacao Receita = ClassificacaoDeImportacao.Receita;
    private const ClassificacaoDeImportacao Interna = ClassificacaoDeImportacao.TransferenciaInterna;

    private const TipoCorrespondencia Contem = TipoCorrespondencia.Contem;
    private const TipoCorrespondencia Prefixo = TipoCorrespondencia.Prefixo;

    /// <summary>
    /// Definição declarativa das regras. Vira <see cref="RegraDeImportacao"/> em <see cref="Montar"/>.
    /// </summary>
    private static readonly (string Padrao, TipoCorrespondencia Tipo, ClassificacaoDeImportacao Classificacao, string? Categoria, int Prioridade, string Descricao)[] Catalogo =
    [
        // ── Transferências internas (100) ────────────────────────────────────
        // O caso que o Campo 7 da análise nomeia: são DEBIT, mas não são despesa. Sem estas
        // regras, aplicar dinheiro em renda fixa apareceria como gasto do mês.
        ("Aplicação RDB", Contem, Interna, null, 100, "Aplicação em RDB"),
        ("Resgate RDB", Contem, Interna, null, 100, "Resgate de RDB"),
        ("Aplicação automática", Contem, Interna, null, 100, "Aplicação automática"),
        ("Resgate automático", Contem, Interna, null, 100, "Resgate automático"),
        ("Aplicação CDB", Contem, Interna, null, 100, "Aplicação em CDB"),
        ("Resgate CDB", Contem, Interna, null, 100, "Resgate de CDB"),
        ("Aplicação em poupança", Contem, Interna, null, 100, "Aplicação em poupança"),
        ("Resgate poupança", Contem, Interna, null, 100, "Resgate de poupança"),
        ("Aplicação Tesouro", Contem, Interna, null, 100, "Aplicação no Tesouro Direto"),
        ("Resgate Tesouro", Contem, Interna, null, 100, "Resgate do Tesouro Direto"),
        ("Pagamento de fatura", Contem, Interna, null, 100, "Pagamento de fatura de cartão"),
        ("Pagamento fatura", Contem, Interna, null, 100, "Pagamento de fatura de cartão"),
        ("Pagto fatura", Contem, Interna, null, 100, "Pagamento de fatura de cartão"),
        ("Transferência entre contas", Contem, Interna, null, 100, "Transferência entre contas próprias"),
        ("Transf entre contas", Contem, Interna, null, 100, "Transferência entre contas próprias"),
        ("Mesma titularidade", Contem, Interna, null, 100, "Transferência de mesma titularidade"),
        ("Caixinha", Contem, Interna, null, 100, "Movimentação de caixinha/reserva"),

        // ── Natureza inequívoca (90) ─────────────────────────────────────────
        ("Salário", Contem, Receita, "Salário", 90, "Salário"),
        ("Proventos", Contem, Receita, "Salário", 90, "Proventos"),
        ("Décimo terceiro", Contem, Receita, "Décimo terceiro", 90, "13º salário"),
        ("Adiantamento salarial", Contem, Receita, "Salário", 90, "Adiantamento salarial"),
        ("Rendimento", Contem, Receita, "Rendimentos", 90, "Rendimento de aplicação"),
        ("Juros sobre capital", Contem, Receita, "Investimentos", 90, "Juros sobre capital próprio"),
        ("Dividendos", Contem, Receita, "Investimentos", 90, "Dividendos"),
        ("Aluguel recebido", Contem, Receita, "Aluguéis recebidos", 90, "Aluguel recebido"),
        ("Reembolso", Contem, Receita, "Reembolsos", 90, "Reembolso"),
        ("Estorno", Contem, Receita, "Reembolsos", 90, "Estorno de compra"),
        ("Devolução", Contem, Receita, "Reembolsos", 90, "Devolução"),
        ("Cashback", Contem, Receita, "Outras receitas", 90, "Cashback"),
        ("Restituição", Contem, Receita, "Outras receitas", 90, "Restituição"),

        // Pix e transferências recebidas entram como Reembolso, e não como renda: quase sempre é
        // acerto de conta entre pessoas, e somá-las ao salário inflaria o indicador de renda do
        // dashboard. Quem recebe renda por Pix reclassifica na prévia — é um clique, e o caminho
        // inverso (descobrir depois que a renda do mês está errada) não tem conserto barato.
        ("Transferência recebida pelo Pix", Prefixo, Receita, "Reembolsos", 85, "Pix recebido"),
        ("Transferência Recebida", Prefixo, Receita, "Reembolsos", 84, "Transferência recebida"),
        ("Pix recebido", Prefixo, Receita, "Reembolsos", 85, "Pix recebido"),
        ("Recebimento Pix", Prefixo, Receita, "Reembolsos", 85, "Pix recebido"),
        ("Depósito recebido", Prefixo, Receita, "Outras receitas", 84, "Depósito recebido"),
        ("TED recebida", Prefixo, Receita, "Reembolsos", 84, "TED recebida"),

        // ── Tarifas e impostos (80) ──────────────────────────────────────────
        ("Tarifa", Contem, Despesa, "Outras despesas", 80, "Tarifa bancária"),
        ("Anuidade", Contem, Despesa, "Outras despesas", 80, "Anuidade"),
        ("IOF", Contem, Despesa, "Impostos e taxas", 80, "IOF"),
        ("IPTU", Contem, Despesa, "Impostos e taxas", 80, "IPTU"),
        ("IPVA", Contem, Despesa, "Impostos e taxas", 80, "IPVA"),
        ("DARF", Contem, Despesa, "Impostos e taxas", 80, "DARF"),
        ("Licenciamento", Contem, Despesa, "Impostos e taxas", 80, "Licenciamento de veículo"),
        ("DETRAN", Contem, Despesa, "Impostos e taxas", 80, "DETRAN"),
        ("Receita Federal", Contem, Despesa, "Impostos e taxas", 80, "Receita Federal"),

        // ── Nomes que são prefixo de outro mais genérico (70) ────────────────
        // "MERCADO LIVRE" precisa ganhar de "MERCADO"; "AMAZON PRIME" de "AMAZON".
        ("Mercado Livre", Contem, Despesa, "Outras despesas", 70, "Mercado Livre"),
        ("Mercado Pago", Contem, Despesa, "Outras despesas", 70, "Mercado Pago"),
        ("Mercado Bitcoin", Contem, Despesa, "Outras despesas", 70, "Mercado Bitcoin"),
        ("Amazon Prime", Contem, Despesa, "Streaming", 70, "Amazon Prime"),
        ("Prime Video", Contem, Despesa, "Streaming", 70, "Prime Video"),
        ("Uber Eats", Contem, Despesa, "Delivery", 70, "Uber Eats"),

        // ── Transporte (60) ──────────────────────────────────────────────────
        ("Uber", Contem, Despesa, "Transporte", 60, "Uber"),
        ("99app", Contem, Despesa, "Transporte", 60, "99"),
        ("99 tecnologia", Contem, Despesa, "Transporte", 60, "99"),
        ("Cabify", Contem, Despesa, "Transporte", 60, "Cabify"),
        ("Estacionamento", Contem, Despesa, "Transporte", 40, "Estacionamento"),
        ("Estapar", Contem, Despesa, "Transporte", 60, "Estapar"),
        ("Zul Digital", Contem, Despesa, "Transporte", 60, "Zona Azul"),
        ("Sem Parar", Contem, Despesa, "Transporte", 60, "Sem Parar"),
        ("ConectCar", Contem, Despesa, "Transporte", 60, "ConectCar"),
        ("Veloe", Contem, Despesa, "Transporte", 60, "Veloe"),
        ("Bilhete Único", Contem, Despesa, "Transporte público", 60, "Bilhete Único"),
        ("RioCard", Contem, Despesa, "Transporte público", 60, "RioCard"),
        ("Metrô", Contem, Despesa, "Transporte público", 40, "Metrô"),

        ("Posto", Contem, Despesa, "Combustível", 40, "Posto de combustível"),
        ("Ipiranga", Contem, Despesa, "Combustível", 60, "Ipiranga"),
        ("Shell", Contem, Despesa, "Combustível", 60, "Shell"),
        ("Petrobras", Contem, Despesa, "Combustível", 60, "Petrobras"),
        ("BR Mania", Contem, Despesa, "Combustível", 60, "BR Mania"),

        ("Oficina", Contem, Despesa, "Manutenção do veículo", 40, "Oficina mecânica"),
        ("Auto Center", Contem, Despesa, "Manutenção do veículo", 40, "Auto center"),
        ("Pneus", Contem, Despesa, "Manutenção do veículo", 40, "Pneus"),

        // ── Alimentação (60) ─────────────────────────────────────────────────
        ("iFood", Contem, Despesa, "Delivery", 60, "iFood"),
        ("Rappi", Contem, Despesa, "Delivery", 60, "Rappi"),
        ("Zé Delivery", Contem, Despesa, "Delivery", 60, "Zé Delivery"),
        ("Aiqfome", Contem, Despesa, "Delivery", 60, "Aiqfome"),
        ("Daki", Contem, Despesa, "Delivery", 60, "Daki"),

        ("Supermercado", Contem, Despesa, "Supermercado", 40, "Supermercado"),
        ("Carrefour", Contem, Despesa, "Supermercado", 60, "Carrefour"),
        ("Pão de Açúcar", Contem, Despesa, "Supermercado", 60, "Pão de Açúcar"),
        ("Assaí", Contem, Despesa, "Supermercado", 60, "Assaí"),
        ("Atacadão", Contem, Despesa, "Supermercado", 60, "Atacadão"),
        ("Sams Club", Contem, Despesa, "Supermercado", 60, "Sam's Club"),
        ("Hortifruti", Contem, Despesa, "Supermercado", 60, "Hortifruti"),
        ("Tenda Atacado", Contem, Despesa, "Supermercado", 60, "Tenda Atacado"),
        // Abaixo dos genéricos do ramo: "Mercado Livre" e "Mercado Pago" já têm regra em 70,
        // mas sobra muito estabelecimento com "mercado" no nome que não é supermercado.
        ("Mercado", Contem, Despesa, "Supermercado", 35, "Mercado"),

        ("Restaurante", Contem, Despesa, "Restaurante", 40, "Restaurante"),
        ("Pizzaria", Contem, Despesa, "Restaurante", 40, "Pizzaria"),
        ("Churrascaria", Contem, Despesa, "Restaurante", 40, "Churrascaria"),
        ("Padaria", Contem, Despesa, "Restaurante", 40, "Padaria"),
        ("Lanchonete", Contem, Despesa, "Restaurante", 40, "Lanchonete"),
        ("Cafeteria", Contem, Despesa, "Restaurante", 40, "Cafeteria"),
        ("McDonalds", Contem, Despesa, "Restaurante", 60, "McDonald's"),
        ("Burger King", Contem, Despesa, "Restaurante", 60, "Burger King"),
        ("Subway", Contem, Despesa, "Restaurante", 60, "Subway"),
        ("Habibs", Contem, Despesa, "Restaurante", 60, "Habib's"),
        ("Outback", Contem, Despesa, "Restaurante", 60, "Outback"),
        ("Starbucks", Contem, Despesa, "Restaurante", 60, "Starbucks"),
        ("Giraffas", Contem, Despesa, "Restaurante", 60, "Giraffas"),
        ("Spoleto", Contem, Despesa, "Restaurante", 60, "Spoleto"),

        // ── Saúde (60) ───────────────────────────────────────────────────────
        ("Farmácia", Contem, Despesa, "Farmácia", 40, "Farmácia"),
        ("Drogaria", Contem, Despesa, "Farmácia", 40, "Drogaria"),
        ("Drogasil", Contem, Despesa, "Farmácia", 60, "Drogasil"),
        ("Droga Raia", Contem, Despesa, "Farmácia", 60, "Droga Raia"),
        ("Pague Menos", Contem, Despesa, "Farmácia", 60, "Pague Menos"),
        ("Panvel", Contem, Despesa, "Farmácia", 60, "Panvel"),
        ("Pacheco", Contem, Despesa, "Farmácia", 60, "Drogarias Pacheco"),

        ("Unimed", Contem, Despesa, "Plano de saúde", 60, "Unimed"),
        ("Amil", Contem, Despesa, "Plano de saúde", 60, "Amil"),
        ("SulAmérica", Contem, Despesa, "Plano de saúde", 60, "SulAmérica"),
        ("Hapvida", Contem, Despesa, "Plano de saúde", 60, "Hapvida"),
        ("NotreDame", Contem, Despesa, "Plano de saúde", 60, "NotreDame Intermédica"),

        ("Laboratório", Contem, Despesa, "Consultas e exames", 40, "Laboratório"),
        ("Hospital", Contem, Despesa, "Consultas e exames", 40, "Hospital"),
        ("Clínica", Contem, Despesa, "Consultas e exames", 40, "Clínica"),
        ("Odonto", Contem, Despesa, "Consultas e exames", 40, "Odontologia"),
        ("Fleury", Contem, Despesa, "Consultas e exames", 60, "Fleury"),

        // ── Assinaturas (60) ─────────────────────────────────────────────────
        ("Netflix", Contem, Despesa, "Streaming", 60, "Netflix"),
        ("Spotify", Contem, Despesa, "Streaming", 60, "Spotify"),
        ("Disney", Contem, Despesa, "Streaming", 60, "Disney+"),
        ("HBO", Contem, Despesa, "Streaming", 60, "HBO Max"),
        ("Globoplay", Contem, Despesa, "Streaming", 60, "Globoplay"),
        ("Deezer", Contem, Despesa, "Streaming", 60, "Deezer"),
        ("Youtube", Contem, Despesa, "Streaming", 60, "YouTube"),
        ("Paramount", Contem, Despesa, "Streaming", 60, "Paramount+"),
        ("Crunchyroll", Contem, Despesa, "Streaming", 60, "Crunchyroll"),

        ("Google", Contem, Despesa, "Aplicativos", 60, "Google"),
        ("Apple.com", Contem, Despesa, "Aplicativos", 60, "Apple"),
        ("iCloud", Contem, Despesa, "Aplicativos", 60, "iCloud"),
        ("Microsoft", Contem, Despesa, "Aplicativos", 60, "Microsoft"),
        ("Adobe", Contem, Despesa, "Aplicativos", 60, "Adobe"),
        ("OpenAI", Contem, Despesa, "Aplicativos", 60, "OpenAI"),
        ("Dropbox", Contem, Despesa, "Aplicativos", 60, "Dropbox"),
        ("Canva", Contem, Despesa, "Aplicativos", 60, "Canva"),
        ("GitHub", Contem, Despesa, "Aplicativos", 60, "GitHub"),
        ("Steam", Contem, Despesa, "Aplicativos", 60, "Steam"),

        // ── Moradia e consumo (60) ───────────────────────────────────────────
        ("Aluguel", Contem, Despesa, "Aluguel ou financiamento", 40, "Aluguel"),
        ("Condomínio", Contem, Despesa, "Moradia", 40, "Condomínio"),
        ("Enel", Contem, Despesa, "Contas de consumo", 60, "Enel"),
        ("Cemig", Contem, Despesa, "Contas de consumo", 60, "Cemig"),
        ("Copel", Contem, Despesa, "Contas de consumo", 60, "Copel"),
        ("CPFL", Contem, Despesa, "Contas de consumo", 60, "CPFL"),
        ("Neoenergia", Contem, Despesa, "Contas de consumo", 60, "Neoenergia"),
        ("Energisa", Contem, Despesa, "Contas de consumo", 60, "Energisa"),
        ("Equatorial", Contem, Despesa, "Contas de consumo", 60, "Equatorial"),
        ("Sabesp", Contem, Despesa, "Contas de consumo", 60, "Sabesp"),
        ("Copasa", Contem, Despesa, "Contas de consumo", 60, "Copasa"),
        ("Cedae", Contem, Despesa, "Contas de consumo", 60, "Cedae"),
        ("Sanepar", Contem, Despesa, "Contas de consumo", 60, "Sanepar"),
        ("Comgás", Contem, Despesa, "Contas de consumo", 60, "Comgás"),
        ("Ultragaz", Contem, Despesa, "Contas de consumo", 60, "Ultragaz"),
        ("Vivo", Contem, Despesa, "Contas de consumo", 60, "Vivo"),
        ("Claro", Contem, Despesa, "Contas de consumo", 60, "Claro"),
        ("Tim Celular", Contem, Despesa, "Contas de consumo", 60, "TIM"),
        ("Oi Fixo", Contem, Despesa, "Contas de consumo", 60, "Oi"),

        // ── Educação (60) ────────────────────────────────────────────────────
        ("Faculdade", Contem, Despesa, "Cursos", 40, "Faculdade"),
        ("Universidade", Contem, Despesa, "Cursos", 40, "Universidade"),
        ("Colégio", Contem, Despesa, "Cursos", 40, "Colégio"),
        ("Udemy", Contem, Despesa, "Cursos", 60, "Udemy"),
        ("Alura", Contem, Despesa, "Cursos", 60, "Alura"),
        ("Coursera", Contem, Despesa, "Cursos", 60, "Coursera"),
        ("Rocketseat", Contem, Despesa, "Cursos", 60, "Rocketseat"),

        // ── Lazer (60) ───────────────────────────────────────────────────────
        ("Cinemark", Contem, Despesa, "Cultura e entretenimento", 60, "Cinemark"),
        ("Cinépolis", Contem, Despesa, "Cultura e entretenimento", 60, "Cinépolis"),
        ("Ingresso.com", Contem, Despesa, "Cultura e entretenimento", 60, "Ingresso.com"),
        ("Sympla", Contem, Despesa, "Cultura e entretenimento", 60, "Sympla"),
        ("Ticketmaster", Contem, Despesa, "Cultura e entretenimento", 60, "Ticketmaster"),
        ("Decolar", Contem, Despesa, "Viagens", 60, "Decolar"),
        ("Booking", Contem, Despesa, "Viagens", 60, "Booking"),
        ("Airbnb", Contem, Despesa, "Viagens", 60, "Airbnb"),
        ("Latam", Contem, Despesa, "Viagens", 60, "LATAM"),
        ("Gol Linhas", Contem, Despesa, "Viagens", 60, "GOL"),
        ("Azul Linhas", Contem, Despesa, "Viagens", 60, "Azul"),
        ("123 Milhas", Contem, Despesa, "Viagens", 60, "123 Milhas"),

        // ── Cuidados pessoais (60) ───────────────────────────────────────────
        ("Smart Fit", Contem, Despesa, "Cuidados pessoais", 60, "Smart Fit"),
        ("Academia", Contem, Despesa, "Cuidados pessoais", 40, "Academia"),
        ("Gympass", Contem, Despesa, "Cuidados pessoais", 60, "Gympass"),
        ("Wellhub", Contem, Despesa, "Cuidados pessoais", 60, "Wellhub"),
        ("Barbearia", Contem, Despesa, "Cuidados pessoais", 40, "Barbearia"),
        ("Cabeleireiro", Contem, Despesa, "Cuidados pessoais", 40, "Cabeleireiro"),

        // ── Compras (60) ─────────────────────────────────────────────────────
        ("Amazon", Contem, Despesa, "Outras despesas", 60, "Amazon"),
        ("Shopee", Contem, Despesa, "Outras despesas", 60, "Shopee"),
        ("AliExpress", Contem, Despesa, "Outras despesas", 60, "AliExpress"),
        ("Magazine Luiza", Contem, Despesa, "Outras despesas", 60, "Magazine Luiza"),
        ("Magalu", Contem, Despesa, "Outras despesas", 60, "Magalu"),
        ("Americanas", Contem, Despesa, "Outras despesas", 60, "Americanas"),
        ("Casas Bahia", Contem, Despesa, "Outras despesas", 60, "Casas Bahia"),
        ("Shein", Contem, Despesa, "Outras despesas", 60, "Shein"),
        ("Renner", Contem, Despesa, "Outras despesas", 60, "Renner"),
        ("Riachuelo", Contem, Despesa, "Outras despesas", 60, "Riachuelo"),
        ("Centauro", Contem, Despesa, "Outras despesas", 60, "Centauro"),
        ("Leroy Merlin", Contem, Despesa, "Outras despesas", 60, "Leroy Merlin"),

        // ── Prefixos de operação (20) ────────────────────────────────────────
        // Sem categoria: dizem *como* o dinheiro se moveu, não *no que* foi gasto. Servem para a
        // prévia mostrar algo reconhecível quando nenhuma regra de estabelecimento casar.
        ("Compra no débito", Prefixo, Despesa, null, 20, "Compra no débito"),
        ("Compra no crédito", Prefixo, Despesa, null, 20, "Compra no crédito"),
        ("Transferência enviada pelo Pix", Prefixo, Despesa, null, 20, "Pix enviado"),
        ("Pix enviado", Prefixo, Despesa, null, 20, "Pix enviado"),
        ("Transferência enviada", Prefixo, Despesa, null, 20, "Transferência enviada"),
        ("Pagamento de boleto", Prefixo, Despesa, null, 20, "Pagamento de boleto"),
        ("Pagamento efetuado", Prefixo, Despesa, null, 20, "Pagamento efetuado"),
        ("Débito automático", Prefixo, Despesa, null, 20, "Débito automático"),
        ("Saque", Prefixo, Despesa, null, 20, "Saque"),
        ("Compra com cartão", Prefixo, Despesa, null, 20, "Compra com cartão"),
    ];

    /// <summary>Materializa o catálogo como entidades prontas para gravar.</summary>
    public static IReadOnlyList<RegraDeImportacao> Montar() =>
    [
        .. Catalogo.Select(regra => RegraDeImportacao.CriarGlobal(
            regra.Padrao,
            regra.Tipo,
            regra.Classificacao,
            regra.Categoria,
            regra.Prioridade,
            regra.Descricao)),
    ];
}
