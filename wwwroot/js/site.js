// Scripts globais da interface.

// Esconde o "Ler completo" quando o texto do versículo já cabe na faixa.
(function () {
    const previa = document.querySelector('[data-verso-preview]');
    const botao = document.querySelector('[data-verso-botao]');
    if (!previa || !botao) {
        return;
    }

    function ajustar() {
        botao.hidden = previa.scrollHeight <= previa.clientHeight + 1;
    }

    ajustar();
    window.addEventListener('resize', ajustar);
})();

// Olho da senha: alterna o campo entre oculto e visível.
//
// Por que delegado no documento: o mesmo script serve as telas de login,
// cadastro e redefinição de senha, e o botão existe em mais de um campo por
// tela (senha e confirmar senha). Um listener no document pega qualquer
// [data-olho-senha] que apareça, inclusive depois de uma troca de conteúdo,
// sem precisar inicializar campo por campo.
//
// O campo é localizado pelo atributo data-olho-alvo do botão, não por ordem:
// assim trocar a posição dos campos no HTML não quebra o botão.
//
// Acessibilidade: o botão nasce como type="button" (não envia o formulário),
// aria-pressed começa em "false" e o texto alterna entre "Mostrar"/"Ocultar".
// O nome acessível completo vem do aria-label, que muda com o estado.
(function () {
    document.addEventListener('click', function (evento) {
        var botao = evento.target.closest('[data-olho-senha]');
        if (!botao) {
            return;
        }

        var campo = document.getElementById(botao.getAttribute('data-olho-alvo'));
        if (!campo) {
            return;
        }

        var visivel = campo.getAttribute('type') === 'text';

        // O foco NÃO muda: o botão continua focado, então quem navega por
        // teclado pode alternar de novo com Enter sem procurar o campo.
        campo.setAttribute('type', visivel ? 'password' : 'text');
        botao.setAttribute('aria-pressed', visivel ? 'false' : 'true');
        botao.setAttribute('aria-label', visivel ? 'Mostrar senha' : 'Ocultar senha');

        // O botão é só ícone: o desenho do olho aberto ou riscado é trocado
        // pelo CSS a partir do aria-pressed. Nada de texto para alternar.
    });
})();

// Rolagem suave para os links internos da página.
(function () {
    const links = document.querySelectorAll('a[href^="#"]');

    function animar(destino) {
        const inicio = window.scrollY;
        const distancia = destino - inicio;
        const duracao = 550;
        const t0 = performance.now();

        function passo(agora) {
            const t = Math.min((agora - t0) / duracao, 1);
            const suave = 1 - Math.pow(1 - t, 3);
            window.scrollTo(0, inicio + distancia * suave);
            if (t < 1) {
                requestAnimationFrame(passo);
            }
        }

        requestAnimationFrame(passo);
    }

    links.forEach(function (link) {
        link.addEventListener('click', function (evento) {
            const href = link.getAttribute('href');
            if (!href || href === '#') {
                return;
            }

            const alvo = document.querySelector(href);
            if (!alvo) {
                return;
            }

            evento.preventDefault();
            const margem = 88;
            const topo = alvo.getBoundingClientRect().top + window.scrollY - margem;
            animar(Math.max(0, topo));
        });
    });
})();
