using System;
using System.Linq;
using System.Web.Http;
using Prosto_ERP_API.Authentication;
namespace Prosto_ERP_API.Controllers {
 public class ERPController : ApiController {
[HttpPost]
        [Route("api/ERPController/GetNews")]
        [Authentication]
        public IHttpActionResult GetNews()
        {
            try
            {
                using (var db = new Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext())
                {
                    var items = db.Select_News_All()
                                  .Select(n => new
                                  {
                                      n.PID,
                                      n.Title_AR,
                                      n.Title_En,
                                      n.Brief_Ar,
                                      n.Brief_En,
                                      n.Details,
                                      Image = "https://mohammaddaraghmeh.com/" + (n.Image ?? ""),   // 👈 Prefix
                              n.Date,
                                      n.Item_Order,
                                      n.AddedUser,
                                      n.AddedDate,
                                      n.ModifyUser,
                                      n.ModifyDate,
                                      n.IsDeleted,
                                      n.IsActive
                                  })
                                  .ToList();

                    return Ok(new
                    {
                        Success = true,
                        Count = items.Count,
                        Data = items
                    });
                }
            }
            catch
            {
                return Content(System.Net.HttpStatusCode.InternalServerError, new
                {
                    Success = false,
                    Message = "An error occurred while loading news."
                });
            }
        }



        [HttpPost]
        [Route("api/ERPController/GetNewsByID")]
        [Authentication]
        public IHttpActionResult GetNewsByID([FromBody] GetNewsByIdModel model)
        {
            try
            {
                if (model == null || model.PID <= 0)
                    return BadRequest("Invalid PID.");

                using (var db = new Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext())
                {
                    var news = db.Select_News_ByID(model.PID)
                                 .Select(n => new
                                 {
                                     n.PID,
                                     n.Title_AR,
                                     n.Title_En,
                                     n.Brief_Ar,
                                     n.Brief_En,
                                     n.Details,
                                     Image = "https://mohammaddaraghmeh.com/" + (n.Image ?? ""), // Prefix مثل GetNews
                                     n.Date,
                                     n.Item_Order,
                                     n.AddedUser,
                                     n.AddedDate,
                                     n.ModifyUser,
                                     n.ModifyDate,
                                     n.IsDeleted,
                                     n.IsActive
                                 })
                                 .FirstOrDefault();

                    if (news == null)
                    {
                        return Content(System.Net.HttpStatusCode.NotFound, new
                        {
                            Success = false,
                            Message = "News not found."
                        });
                    }

                    return Ok(new
                    {
                        Success = true,
                        Data = news
                    });
                }
            }
            catch
            {
                return Content(System.Net.HttpStatusCode.InternalServerError, new
                {
                    Success = false,
                    Message = "An error occurred while retrieving news details."
                });
            }
        }
 }
 public class GetNewsByIdModel { public int PID {get;set;} }
}
