<%@ Control Language="VB" %>
<div class="portal-news" data-news-list="1"><asp:Repeater ID="items" runat="server"><ItemTemplate>
 <article data-title='<%#: Convert.ToString(Eval("Title_AR")) & " " & Convert.ToString(Eval("Title_En")) %>' class="portal-news-item" data-brand-id='<%#: Eval("Brand_ID") %>' data-brand-name='<%#: Eval("Brand_Name") %>'>
  <img class="portal-news-thumb" src='<%#: Eval("SafeImage") %>' alt="" loading="lazy" />
  <div class="flex-grow-1 portal-news-content"><h3 class="h6 mb-1 fw-bold"><%#: Eval("SafeTitle") %></h3><p class="text-muted small mb-2 portal-news-brief"><%#: Eval("SafeBrief") %></p>
   <div class="portal-news-meta"><time class="small text-muted"><%#: Eval("SafeDate") %></time><a class="btn btn-sm btn-label-primary" href='<%#: Eval("DetailUrl") %>'>عرض التفاصيل<i class="fa-solid fa-arrow-left ms-1" aria-hidden="true"></i></a></div>
  </div>
 </article></ItemTemplate></asp:Repeater><asp:Panel ID="empty" runat="server" CssClass="text-center text-muted p-4">لا توجد أخبار متاحة حاليًا.</asp:Panel></div>
