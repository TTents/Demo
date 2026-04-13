using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Acme.BookStore.Persons;
using Volo.Abp.AspNetCore.Mvc;
using System;

namespace Acme.BookStore.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PersonController : AbpControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PersonController> _logger;

    public PersonController(IConfiguration configuration, ILogger<PersonController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }
    /// <summary>
    /// 查询人员
    /// </summary>
    /// <returns></returns>
    [HttpGet("GetAll")]
    public ActionResult<List<PersonDto>> GetAll()
    {
        var list = new List<PersonDto>();

        var connStr = _configuration.GetConnectionString("MasterDb") ?? _configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            _logger.LogWarning("Connection string 'MasterDb' not found.");
            return BadRequest("Connection string 'MasterDb' not configured.");
        }

        using var conn = new SqlConnection(connStr);
        using var cmd = new SqlCommand(@"SELECT Id, PersonCode, Name, Gender, BirthDate, Nationality, IdCard, Phone, Email, Address, Status, CreatedTime, UpdatedTime, Remark FROM dbo.Person", conn);
        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var dto = new PersonDto
            {
                Id = reader.GetInt64(0),
                PersonCode = reader.IsDBNull(1) ? null : reader.GetString(1),
                Name = reader.GetString(2),
                Gender = reader.IsDBNull(3) ? null : (byte?)reader.GetByte(3),
                BirthDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                Nationality = reader.IsDBNull(5) ? null : reader.GetString(5),
                IdCard = reader.IsDBNull(6) ? null : reader.GetString(6),
                Phone = reader.IsDBNull(7) ? null : reader.GetString(7),
                Email = reader.IsDBNull(8) ? null : reader.GetString(8),
                Address = reader.IsDBNull(9) ? null : reader.GetString(9),
                Status = reader.GetByte(10),
                CreatedTime = reader.GetDateTime(11),
                UpdatedTime = reader.GetDateTime(12),
                Remark = reader.IsDBNull(13) ? null : reader.GetString(13)
            };

            list.Add(dto);
        }

        return Ok(list);
    }
    /// <summary>
    /// 分页查询
    /// </summary>
    /// <param name="skipCount"></param>
    /// <param name="maxResultCount"></param>
    /// <returns></returns>
    [HttpGet("GetPaged")]
    public ActionResult<PagedResultDto<PersonDto>> GetPaged(int pageNumber = 1, int pageSize = 10)
    {
        if (pageNumber < 1) return BadRequest("pageNumber must be >= 1");
        if (pageSize < 1) return BadRequest("pageSize must be >= 1");

        var connStr = _configuration.GetConnectionString("MasterDb") ?? _configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            _logger.LogWarning("Connection string 'MasterDb' not found.");
            return BadRequest("Connection string 'MasterDb' not configured.");
        }

        var list = new List<PersonDto>();
        var offset = (pageNumber - 1) * pageSize;

        using var conn = new SqlConnection(connStr);
        conn.Open();

        // get total count
        using (var countCmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Person", conn))
        {
            var total = Convert.ToInt32(countCmd.ExecuteScalar() ?? 0);

            // use ORDER BY + OFFSET FETCH for proper paging (requires deterministic order)
            using var cmd = new SqlCommand(@"SELECT Id, PersonCode, Name, Gender, BirthDate, Nationality, IdCard, Phone, Email, Address, Status, CreatedTime, UpdatedTime, Remark
FROM dbo.Person
ORDER BY Id
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY", conn);
            cmd.Parameters.AddWithValue("@Offset", offset);
            cmd.Parameters.AddWithValue("@PageSize", pageSize);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dto = new PersonDto
                {
                    Id = reader.GetInt64(0),
                    PersonCode = reader.IsDBNull(1) ? null : reader.GetString(1),
                    Name = reader.GetString(2),
                    Gender = reader.IsDBNull(3) ? null : (byte?)reader.GetByte(3),
                    BirthDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                    Nationality = reader.IsDBNull(5) ? null : reader.GetString(5),
                    IdCard = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Phone = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Email = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Address = reader.IsDBNull(9) ? null : reader.GetString(9),
                    Status = reader.GetByte(10),
                    CreatedTime = reader.GetDateTime(11),
                    UpdatedTime = reader.GetDateTime(12),
                    Remark = reader.IsDBNull(13) ? null : reader.GetString(13)
                };

                list.Add(dto);
            }

            return Ok(new PagedResultDto<PersonDto>(total, list));
        }
    }
    /// <summary>
    /// 添加人员
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPost("Create")]
    public ActionResult<PersonDto> Create([FromBody] CreateUpdatePersonDto input)
    {
        // 基本校验（因为 Phone/Email 在 DB 是 NOT NULL）
        if (string.IsNullOrWhiteSpace(input.Phone) || string.IsNullOrWhiteSpace(input.Email))
        {
            return BadRequest("Phone and Email are required.");
        }

        var connStr = _configuration.GetConnectionString("MasterDb") ?? _configuration.GetConnectionString("Default");
        using var conn = new SqlConnection(connStr);

        try
        {
            // 1) 先检查是否已存在相同 phone 或 email
            using (var checkCmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Person WHERE Phone = @Phone OR Email = @Email", conn))
            {
                checkCmd.Parameters.AddWithValue("@Phone", input.Phone.Trim());
                checkCmd.Parameters.AddWithValue("@Email", input.Email.Trim());
                conn.Open();
                var exists = Convert.ToInt32(checkCmd.ExecuteScalar()) > 0;
                if (exists)
                {
                    return Conflict("Phone or Email already exists.");
                }
                conn.Close();
            }

            // 2) 执行插入
            using (var cmd = new SqlCommand(@"INSERT INTO dbo.Person (PersonCode, Name, Gender, BirthDate, Nationality, IdCard, Phone, Email, Address, Status, CreatedTime, UpdatedTime, Remark)
VALUES (@PersonCode, @Name, @Gender, @BirthDate, @Nationality, @IdCard, @Phone, @Email, @Address, @Status, GETDATE(), GETDATE(), @Remark); SELECT SCOPE_IDENTITY();", conn))
            {
                cmd.Parameters.AddWithValue("@PersonCode", (object?)input.PersonCode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Name", input.Name);
                cmd.Parameters.AddWithValue("@Gender", (object?)input.Gender ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@BirthDate", (object?)input.BirthDate ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Nationality", (object?)input.Nationality ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@IdCard", (object?)input.IdCard ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Phone", input.Phone.Trim());
                cmd.Parameters.AddWithValue("@Email", input.Email.Trim());
                cmd.Parameters.AddWithValue("@Address", (object?)input.Address ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Status", (object?)input.Status ?? 1);
                cmd.Parameters.AddWithValue("@Remark", (object?)input.Remark ?? DBNull.Value);

                conn.Open();
                var idObj = cmd.ExecuteScalar();
                var id = Convert.ToInt64(idObj);
                return CreatedAtAction(nameof(GetAll), new { id }, new PersonDto { Id = id, Name = input.Name, PersonCode = input.PersonCode, Gender = input.Gender ?? 0, BirthDate = input.BirthDate, Nationality = input.Nationality, IdCard = input.IdCard, Phone = input.Phone, Email = input.Email, Address = input.Address, Status = (byte)(input.Status ?? 1), CreatedTime = DateTime.Now, UpdatedTime = DateTime.Now, Remark = input.Remark });
            }
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601) // unique constraint violations
        {
            // 并发情形下仍可能抛唯一约束异常，捕获并返回友好错误
            _logger.LogWarning(ex, "Unique constraint violation on insert Person.");
            return Conflict("Phone or Email already exists.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating person.");
            return StatusCode(500, "Internal server error.");
        }
    }
    /// <summary>
    /// 修改人员信息
    /// </summary>
    /// <param name="id"></param>
    /// <param name="input"></param>
    /// <returns></returns>
    [HttpPut("Update/{id}")]
    public ActionResult Update(long id, [FromBody] CreateUpdatePersonDto input)
    {
        var connStr = _configuration.GetConnectionString("MasterDb") ?? _configuration.GetConnectionString("Default");
        using var conn = new SqlConnection(connStr);
        using var cmd = new SqlCommand(@"UPDATE dbo.Person SET PersonCode=@PersonCode, Name=@Name, Gender=@Gender, BirthDate=@BirthDate, Nationality=@Nationality, IdCard=@IdCard, Phone=@Phone, Email=@Email, Address=@Address, Status=@Status, UpdatedTime=GETDATE(), Remark=@Remark WHERE Id=@Id", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@PersonCode", (object?)input.PersonCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Name", input.Name);
        cmd.Parameters.AddWithValue("@Gender", (object?)input.Gender ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@BirthDate", (object?)input.BirthDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Nationality", (object?)input.Nationality ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@IdCard", (object?)input.IdCard ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Phone", (object?)input.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Email", (object?)input.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Address", (object?)input.Address ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", (object?)input.Status ?? 1);
        cmd.Parameters.AddWithValue("@Remark", (object?)input.Remark ?? DBNull.Value);
        conn.Open();
        var rows = cmd.ExecuteNonQuery();
        if (rows <= 0) return NotFound();
        return NoContent();
    }
    /// <summary>
    /// 删除人员
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpDelete("Delete/{id}")]
    public ActionResult Delete(long id)
    {
        var connStr = _configuration.GetConnectionString("MasterDb") ?? _configuration.GetConnectionString("Default");
        using var conn = new SqlConnection(connStr);
        using var cmd = new SqlCommand(@"DELETE FROM dbo.Person WHERE Id=@Id", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        conn.Open();
        var rows = cmd.ExecuteNonQuery();
        if (rows <= 0) return NotFound();
        return NoContent();
    }
}
