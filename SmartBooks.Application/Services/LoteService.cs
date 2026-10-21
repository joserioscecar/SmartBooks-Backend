using AutoMapper;
using SmartBooks.Application.DTOs.Lotes;
using SmartBooks.Application.Interfaces;
using SmartBooks.Domain;
using SmartBooks.Domain.Entities;
using SmartBooks.Domain.Exceptions;
using SmartBooks.Domain.Interfaces;

namespace SmartBooks.Application.Services;

public class LoteService : ILoteService
{

    private readonly ILoteRepository _repo;
    private readonly IMapper _mapper;

    public LoteService(ILoteRepository repo, IMapper mapper)
    {
        _repo = repo;
        _mapper = mapper;
    }

    public async Task AddAsync(int lote)
    {
        var year = lote / 10;
        var semestre = lote % 10;
        if (year < 2000 || year > 2100 || (semestre != 1 && semestre != 2))
            throw new RuleBusinessException("El lote debe tener el formato YYYY1 o YYYY2, con un año entre 2000 y 2100.");

        var inicioSemestre = new DateTime(year, semestre == 1 ? 1 : 7, 1);
        var fechaMinimaCreacion = inicioSemestre.AddMonths(-2);
        if (ColombiaDateTime.Now.Date < fechaMinimaCreacion)
            throw new RuleBusinessException($"El lote {lote} solo se puede crear desde el {fechaMinimaCreacion:dd/MM/yyyy}, dos meses antes del inicio del semestre.");

        var loteExistente = await _repo.ExisteLoteAsync(lote);

        if (loteExistente)
        {
            throw new RuleBusinessException("El lote ya existe.");
        }

        var nuevoLote = new Lote
        {
            Codigo = lote,

        };

        await _repo.AddAsync(nuevoLote);
    
    }

    public async Task<IEnumerable<LoteDto>> GetLotesAsync()
    {

        var lotes = await _repo.GetLotesAsync();


        return _mapper.Map<IEnumerable<LoteDto>>(lotes);

    }


}
