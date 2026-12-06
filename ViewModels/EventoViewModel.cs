using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace IBNB.ViewModels
{
    public class EventoViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Informe o título do evento.")]
        [Display(Name = "Título")]
        [StringLength(150, ErrorMessage = "O título pode ter no máximo 150 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a descrição do evento.")]
        [Display(Name = "Descrição")]
        [StringLength(2000, ErrorMessage = "A descrição pode ter no máximo 2000 caracteres.")]
        public string Descricao { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a data e hora do evento.")]
        [Display(Name = "Data e Hora")]
        public DateTime DataHora { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Informe o local do evento.")]
        [Display(Name = "Local")]
        [StringLength(200, ErrorMessage = "O local pode ter no máximo 200 caracteres.")]
        public string Local { get; set; } = string.Empty;

        [Display(Name = "Departamento")]
        [StringLength(60, ErrorMessage = "O departamento pode ter no máximo 60 caracteres.")]
        public string? Departamento { get; set; }

        [Required(ErrorMessage = "Informe se o evento é recorrente.")]
        [Display(Name = "Este evento é recorrente?")]
        public bool IsRecorrente { get; set; }

        [Display(Name = "Tipo de Recorrência")]
        public string? TipoRecorrencia { get; set; } = "Nunca";

        [Display(Name = "Frequência")]
        public string? FrequenciaPersonalizada { get; set; }

        [Required(ErrorMessage = "Informe o intervalo da recorrência.")]
        [Display(Name = "Intervalo")]
        [Range(1, 365, ErrorMessage = "O intervalo deve ser maior que zero.")]
        public int IntervaloRecorrencia { get; set; } = 1;

        [Display(Name = "Índice da Semana")]
        public int? IndiceSemana { get; set; }

        [Display(Name = "Dia da Semana")]
        public DayOfWeek? DiaDaSemana { get; set; }

        // Upload da imagem do evento
        [Display(Name = "Imagem do Evento")]
        public IFormFile? ImagemUpload { get; set; }
    }
}
