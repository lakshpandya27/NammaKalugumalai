using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("admin")]
public class AdminController : ControllerBase
{
    private readonly IMongoDatabase _db;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IMongoDatabase db, ILogger<AdminController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet("api/metrics")]
    public async Task<IActionResult> GetMetrics()
    {
        long postsCount = 0;
        long categoriesCount = 0;
        long totalOrders = 0;
        decimal totalRevenue = 0;

        try
        {
            var postsCol = _db.GetCollection<BsonDocument>("Posts");
            var categoriesCol = _db.GetCollection<BsonDocument>("Categories");
            var ordersCol = _db.GetCollection<BsonDocument>("Orders");

            postsCount = await postsCol.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
            categoriesCount = await categoriesCol.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);

            var orders = await ordersCol.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync();
            totalOrders = orders.Count;

            foreach (var order in orders)
            {
                if (order.Contains("price") && order["price"].IsNumeric)
                {
                    totalRevenue += Convert.ToDecimal(order["price"].ToDouble());
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Metrics database read bypassed: {Message}", ex.Message);
        }

        return Ok(new
        {
            totalUsers = Math.Max(AuthController.Users.Count, 1),
            totalPosts = postsCount,
            totalCategories = categoriesCount,
            totalOrders = totalOrders,
            totalRevenue = totalRevenue
        });
    }

    

    [HttpGet]
    [HttpGet("dashboard")]
    [Produces("text/html")]
    public ContentResult GetDashboard()
    {
        var html = @"<!DOCTYPE html>
<html lang=""ta"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>👑 நம்ம கழுகுமலை - Production Admin Suite</title>
    <style>
        * { box-sizing: border-box; margin: 0; padding: 0; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        body { background: #0f172a; color: #1e293b; display: flex; min-height: 100vh; font-size: 14px; }
        .sidebar { width: 260px; background: #1e1b4b; color: #fff; padding: 24px 16px; display: flex; flex-direction: column; flex-shrink: 0; }
        .sidebar h2 { font-size: 19px; font-weight: 900; color: #c7d2fe; margin-bottom: 24px; padding-left: 8px; }
        .nav-btn { display: flex; align-items: center; gap: 10px; width: 100%; padding: 12px 14px; margin-bottom: 6px; background: transparent; border: none; border-radius: 8px; color: #cbd5e1; font-size: 14px; font-weight: 600; cursor: pointer; text-align: left; }
        .nav-btn:hover, .nav-btn.active { background: #4338ca; color: #ffffff; }
        .main { flex: 1; background: #f8fafc; padding: 30px; overflow-y: auto; }
        .container { max-width: 1200px; margin: 0 auto; }
        .header-card { background: linear-gradient(135deg, #4f46e5 0%, #7c3aed 100%); color: white; padding: 24px; border-radius: 14px; margin-bottom: 24px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 14px; }
        .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 16px; margin-bottom: 24px; }
        .widget-card { background: white; padding: 20px; border-radius: 12px; border: 1px solid #e2e8f0; cursor: pointer; transition: 0.15s; }
        .widget-card:hover { transform: translateY(-3px); border-color: #6366f1; }
        .widget-card h4 { font-size: 12px; color: #64748b; text-transform: uppercase; font-weight: 700; }
        .widget-card .val { font-size: 28px; font-weight: 900; color: #0f172a; margin-top: 8px; }
        .card-green { color: #16a34a !important; }
        .section { background: white; border-radius: 12px; padding: 24px; border: 1px solid #e2e8f0; margin-bottom: 24px; }
        .section-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; flex-wrap: wrap; gap: 10px; }
        .tab-pane { display: none; }
        .tab-pane.active { display: block; }
        .form-group { margin-bottom: 14px; }
        label { display: block; font-size: 13px; font-weight: 700; color: #475569; margin-bottom: 6px; }
        input, select, textarea { width: 100%; padding: 10px 12px; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 14px; }
        .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
        .file-dropzone { border: 2px dashed #6366f1; background: #eef2ff; border-radius: 10px; padding: 20px; text-align: center; cursor: pointer; position: relative; }
        .file-dropzone input[type=""file""] { position: absolute; top: 0; left: 0; width: 100%; height: 100%; opacity: 0; cursor: pointer; }
        .preview-box { margin-top: 14px; display: none; text-align: center; background: #f1f5f9; padding: 12px; border-radius: 8px; }
        .preview-box img, .preview-box video { max-width: 100%; max-height: 240px; border-radius: 6px; }
        .btn-primary { background: #4f46e5; color: white; border: none; padding: 10px 18px; border-radius: 8px; font-weight: 700; cursor: pointer; }
        .btn-danger { background: #ef4444; color: white; border: none; padding: 6px 10px; border-radius: 6px; font-size: 12px; cursor: pointer; }
        .btn-success { background: #16a34a; color: white; border: none; padding: 6px 10px; border-radius: 6px; font-size: 12px; font-weight: 700; text-decoration: none; }
        table { width: 100%; border-collapse: collapse; text-align: left; }
        th, td { padding: 12px 14px; border-bottom: 1px solid #f1f5f9; font-size: 13px; }
        th { background: #f8fafc; font-weight: 700; }
        .badge { display: inline-block; padding: 3px 8px; border-radius: 12px; font-size: 11px; font-weight: 700; background: #e0e7ff; color: #4338ca; }
        .badge-green { background: #dcfce7; color: #15803d; }
        .badge-utr { background: #fef08a; color: #854d0e; font-weight: 800; }
        .post-item { display: flex; gap: 14px; align-items: center; padding: 14px; border-bottom: 1px solid #f1f5f9; }
        .post-item img, .post-item video { width: 68px; height: 68px; object-fit: cover; border-radius: 8px; }
    </style>
</head>
<body>
    <div class=""sidebar"">
        <h2>👑 நம்ம கழுகுமலை</h2>
        <button class=""nav-btn active"" id=""btn-metrics"" onclick=""showTab('metrics')"">📊 System Overview</button>
        
        <button class=""nav-btn"" id=""btn-posts"" onclick=""showTab('posts')"">🛍️ Manage Posts</button>
        <button class=""nav-btn"" id=""btn-categories"" onclick=""showTab('categories')"">🗂️ Categories</button>
        <button class=""nav-btn"" id=""btn-orders"" onclick=""showTab('orders')"">💳 Orders & UPI / UTR</button>
        <button class=""nav-btn"" id=""btn-users"" onclick=""showTab('users')"">👥 Resident Directory</button>
        <a href=""/swagger"" target=""_blank"" class=""nav-btn"" style=""margin-top: auto; text-decoration: none;"">⚡ Swagger API Docs ↗</a>
    </div>

    <div class=""main"">
        <div class=""container"">
            <div class=""header-card"">
                <div>
                    <h1>👑 Admin Control Suite</h1>
                    <p>Clean Media Storage, Instant UPI Verification & CSV Exports</p>
                </div>
                <div style=""display: flex; gap: 10px;"">
                    <button onclick=""loadAllData()"" class=""btn-primary"" style=""background: rgba(255,255,255,0.2);"">🔄 Refresh</button>
                </div>
            </div>

            <!-- TAB 1: METRICS -->
            <div id=""tab-metrics"" class=""tab-pane active"">
                <div class=""grid"">
                    <div class=""widget-card"" onclick=""showTab('users')""><h4>Total Residents</h4><div class=""val"" id=""m-users"">0</div></div>
                    <div class=""widget-card"" onclick=""showTab('posts')""><h4>Active Posts</h4><div class=""val"" id=""m-posts"">0</div></div>
                    <div class=""widget-card"" onclick=""showTab('orders')""><h4>Orders & Inquiries</h4><div class=""val"" id=""m-orders"">0</div></div>
                    <div class=""widget-card"" onclick=""showTab('orders')""><h4>UPI Revenue</h4><div class=""val card-green"" id=""m-revenue"">0</div></div>
                </div>
            </div>

            <!-- TAB 2: PUBLISH POST -->
            <div id=""tab-publish"" class=""tab-pane"">
                <div class=""section"">
                    <div class=""section-head""><h3>📝 Publish Post with Clean File Upload</h3></div>
                    <form id=""publishForm"" onsubmit=""handlePublish(event)"">
                        <div class=""form-row"">
                            <div class=""form-group""><label>Title (English) *</label><input type=""text"" id=""p-title"" required placeholder=""e.g. Traditional Handloom Shirt""></div>
                            <div class=""form-group""><label>Title (Tamil)</label><input type=""text"" id=""p-titleTamil"" placeholder=""e.g. பாரம்பரிய சட்டை""></div>
                        </div>
                        <div class=""form-group""><label>Category *</label><select id=""p-category""></select></div>
                        <div class=""form-group"">
                            <label>Media File (Uploads directly to /uploads folder) *</label>
                            <div class=""file-dropzone"">
                                <span id=""dropzone-text"">📁 Click or Drag & Drop Image / Video</span>
                                <input type=""file"" id=""p-file"" accept=""image/*,video/*"" onchange=""handleFileSelected(event)"" required />
                            </div>
                            <div id=""media-preview-box"" class=""preview-box"">
                                <img id=""media-preview-img"" style=""display:none;"" />
                                <video id=""media-preview-vid"" style=""display:none;"" controls></video>
                                <p id=""media-file-info"" style=""font-size: 11px; color: #64748b; margin-top: 6px;""></p>
                            </div>
                        </div>
                        <div class=""form-group""><label>Caption</label><textarea id=""p-caption"" rows=""3"" placeholder=""Item details...""></textarea></div>
                        <div style=""background: #f8fafc; padding: 16px; border-radius: 8px; border: 1px solid #e2e8f0; margin-bottom: 16px;"">
                            <h4 style=""font-size: 13px; color: #4338ca; margin-bottom: 10px;"">🏷️ Tag Marketplace Product (Optional)</h4>
                            <div class=""form-row"">
                                <div class=""form-group""><label>Product Name</label><input type=""text"" id=""p-itemName"" placeholder=""e.g. Cotton Shirt""></div>
                                <div class=""form-group""><label>Price ()</label><input type=""number"" id=""p-itemPrice"" placeholder=""499""></div>
                            </div>
                            <div class=""form-group""><label>Available Sizes</label><input type=""text"" id=""p-itemSizes"" placeholder=""S, M, L, XL""></div>
                        </div>
                        
                    </form>
                </div>
            </div>

            <!-- TAB 3: POSTS -->
            <div id=""tab-posts"" class=""tab-pane"">
                <div class=""section"">
                    <div class=""section-head"">
                        <h3>🛍️ Published Posts</h3>
                        <button onclick=""showTab('publish')"" class=""btn-primary"">+ Add Post</button>
                    </div>
                    <div id=""postsList"">Loading posts...</div>
                </div>
            </div>

            <!-- TAB 4: CATEGORIES -->
            <div id=""tab-categories"" class=""tab-pane"">
                <div class=""section"">
                    <div class=""section-head""><h3>🗂️ Add New Category</h3></div>
                    <form id=""catForm"" onsubmit=""handleAddCategory(event)"">
                        <div class=""form-row"">
                            <div class=""form-group""><label>Name (English)</label><input type=""text"" id=""c-name"" required placeholder=""e.g. Textiles""></div>
                            <div class=""form-group""><label>Name (Tamil)</label><input type=""text"" id=""c-nameTamil"" placeholder=""e.g. துணிகள்""></div>
                            <div class=""form-group""><label>Icon</label><input type=""text"" id=""c-icon"" value=""🛍️""></div>
                            <div class=""form-group"" style=""display:flex;align-items:flex-end;""><button type=""submit"" class=""btn-primary"">+ Add</button></div>
                        </div>
                    </form>
                </div>
                <div class=""section"">
                    <table id=""categoriesTable""><thead><tr><th>Icon</th><th>EN</th><th>TA</th><th>Action</th></tr></thead><tbody></tbody></table>
                </div>
            </div>

            <!-- TAB 5: ORDERS -->
            <div id=""tab-orders"" class=""tab-pane"">
                <div class=""section"">
                    <table id=""ordersTable""><thead><tr><th>Item</th><th>Price</th><th>Customer</th><th>Phone</th><th>UTR Number</th><th>Status</th><th>Actions</th></tr></thead><tbody></tbody></table>
                </div>
            </div>

            <!-- TAB 6: RESIDENTS -->
            <div id=""tab-users"" class=""tab-pane"">
                <div class=""section"">
                    <table id=""usersTable""><thead><tr><th>Resident</th><th>Location</th><th>Role</th><th>Vendor UPI</th><th>Action</th></tr></thead><tbody></tbody></table>
                </div>
            </div>
        </div>
    </div>

    <script>
        let cachedPosts = [];
        let cachedCategories = [];
        let cachedOrders = [];
        let cachedUsers = [];
        let selectedFile = null;

        function showTab(tabId) {
            document.querySelectorAll('.tab-pane').forEach(el => el.classList.remove('active'));
            document.querySelectorAll('.nav-btn').forEach(el => el.classList.remove('active'));
            document.getElementById('tab-' + tabId).classList.add('active');
            document.getElementById('btn-' + tabId).classList.add('active');
        }

        function handleFileSelected(e) {
            selectedFile = e.target.files[0];
            if (!selectedFile) return;

            document.getElementById('dropzone-text').innerText = '✅ Selected: ' + selectedFile.name;
            document.getElementById('media-file-info').innerText = `${selectedFile.name} (${(selectedFile.size / 1024 / 1024).toFixed(2)} MB)`;
            document.getElementById('media-preview-box').style.display = 'block';

            const url = URL.createObjectURL(selectedFile);
            if (selectedFile.type.startsWith('video/')) {
                document.getElementById('media-preview-img').style.display = 'none';
                const vid = document.getElementById('media-preview-vid');
                vid.style.display = 'inline-block';
                vid.src = url;
            } else {
                document.getElementById('media-preview-vid').style.display = 'none';
                const img = document.getElementById('media-preview-img');
                img.style.display = 'inline-block';
                img.src = url;
            }
        }

        async function loadAllData() {
            try {
                const [mRes, cRes, pRes, oRes, uRes] = await Promise.all([
                    fetch('/admin/api/metrics'),
                    fetch('/api/categories'),
                    fetch('/api/posts?limit=50'),
                    fetch('/api/orders'),
                    fetch('/admin/api/users')
                ]);

                const m = await mRes.json();
                document.getElementById('m-users').innerText = m.totalUsers || 0;
                document.getElementById('m-posts').innerText = m.totalPosts || 0;
                document.getElementById('m-orders').innerText = m.totalOrders || 0;
                document.getElementById('m-revenue').innerText = '' + (m.totalRevenue || 0);

                cachedCategories = await cRes.json();
                const catSelect = document.getElementById('p-category');
                const catTbody = document.querySelector('#categoriesTable tbody');
                catSelect.innerHTML = '';
                catTbody.innerHTML = '';
                cachedCategories.forEach(c => {
                    catSelect.innerHTML += `<option value=""${c.name}"">${c.icon || '🛍️'} ${c.name}</option>`;
                    catTbody.innerHTML += `<tr><td>${c.icon || ''}</td><td>${c.name}</td><td>${c.nameTamil || ''}</td><td><button onclick=""deleteCat('${c.id}')"" class=""btn-danger"">Delete</button></td></tr>`;
                });

                const pData = await pRes.json();
                cachedPosts = pData.items || pData || [];
                const pContainer = document.getElementById('postsList');
                pContainer.innerHTML = '';
                cachedPosts.forEach(p => {
                    const isVideo = p.mediaType === 'video';
                    const mediaHtml = isVideo 
                        ? `<video src=""${p.mediaUrl}"" style=""width:68px;height:68px;object-fit:cover;border-radius:8px;"" muted></video>`
                        : `<img src=""${p.mediaUrl || 'https://via.placeholder.com/68'}"" />`;

                    pContainer.innerHTML += `
                        <div class=""post-item"">
                            ${mediaHtml}
                            <div style=""flex: 1;"">
                                <strong style=""font-size: 15px;"">${p.title}</strong>
                                <p style=""font-size: 12px; color: #64748b;"">${p.category || 'General'} • ${p.items && p.items[0] ? p.items[0].price : 0}</p>
                            </div>
                            <button onclick=""deletePost('${p.id}')"" class=""btn-danger"">Delete</button>
                        </div>
                    `;
                });

                cachedOrders = await oRes.json();
                const oTbody = document.querySelector('#ordersTable tbody');
                oTbody.innerHTML = '';
                cachedOrders.forEach(o => {
                    const utr = o.utrNumber ? `<span class=""badge badge-utr"">${o.utrNumber}</span>` : '<span style=""color: #94a3b8;"">Pending</span>';
                    const isDone = o.status === 'Completed';
                    oTbody.innerHTML += `
                        <tr>
                            <td><strong>${o.itemName || 'Item'}</strong></td>
                            <td>${o.price || 0}</td>
                            <td>${o.userName || 'Resident'}</td>
                            <td>${o.userPhone || ''}</td>
                            <td>${utr}</td>
                            <td><span class=""badge ${isDone ? 'badge-green' : ''}"">${o.status || 'Pending'}</span></td>
                            <td>
                                <a href=""https://wa.me/91${(o.userPhone||'').replace(/[^0-9]/g,'')}"" target=""_blank"" class=""btn-success"" style=""margin-right:4px;"">WhatsApp</a>
                                ${!isDone ? `<button onclick=""verifyOrder('${o.id}')"" class=""btn-primary"" style=""padding: 4px 8px; font-size:11px;"">Verify</button>` : ''}
                            </td>
                        </tr>
                    `;
                });

                cachedUsers = await uRes.json();
                const uTbody = document.querySelector('#usersTable tbody');
                uTbody.innerHTML = '';
                cachedUsers.forEach(u => {
                    const isAdmin = u.isAdmin || u.IsAdmin;
                    const upiId = u.upiId || u.UpiId || '';
                    const userId = u.id || u._id;
                    const userName = u.name || u.Name || 'Resident';
                    const userPhone = u.phone || u.Phone || '';
                    
                    uTbody.innerHTML += `
                        <tr>
                            <td><strong>${userName}</strong><br><small style=""color:#64748b;"">${userPhone}</small></td>
                            <td>${u.location || u.Location || 'Kalugumalai'}</td>
                            <td><span class=""badge ${isAdmin ? 'badge-green' : ''}"">${isAdmin ? '👑 Admin' : 'Resident'}</span></td>
                            <td><code>${upiId || 'Not Set'}</code></td>
                            <td>
                                <button onclick=""openManageModal('${userId}', '${userName}', ${isAdmin}, '${upiId}')"" class=""btn-primary"" style=""padding:6px 12px; font-size:11px;"">
                                    ⚙️ Manage Role & UPI
                                </button>
                            </td>
                        </tr>`;
                });

            } catch (err) { console.error('Data load error:', err); }
        }

        async function handlePublish(e) {
            e.preventDefault();
            if (!selectedFile) { alert('Please select a file.'); return; }

            const submitBtn = document.getElementById('p-submit-btn');
            submitBtn.disabled = true;
            submitBtn.innerText = '⏳ Uploading File...';

            try {
                const formData = new FormData();
                formData.append('file', selectedFile);

                const uploadRes = await fetch('/api/media/upload', { method: 'POST', body: formData });
                const uploadData = await uploadRes.json();
                if (!uploadRes.ok || !uploadData.success) throw new Error(uploadData.message || 'File upload failed');

                const itemName = document.getElementById('p-itemName').value;
                const price = parseFloat(document.getElementById('p-itemPrice').value) || 0;
                const sizes = document.getElementById('p-itemSizes').value.split(',').map(s => s.trim()).filter(Boolean);

                const payload = {
                    title: document.getElementById('p-title').value,
                    titleTamil: document.getElementById('p-titleTamil').value,
                    category: document.getElementById('p-category').value,
                    mediaUrl: uploadData.url,
                    mediaType: uploadData.mediaType,
                    caption: document.getElementById('p-caption').value,
                    items: itemName ? [{ name: itemName, price: price, sizes: sizes }] : []
                };

                const res = await fetch('/api/posts', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
                });

                if (res.ok) {
                    alert('✅ Post and media uploaded successfully!');
                    document.getElementById('publishForm').reset();
                    document.getElementById('media-preview-box').style.display = 'none';
                    selectedFile = null;
                    showTab('posts');
                    loadAllData();
                } else {
                    alert('Failed to publish post.');
                }
            } catch (err) {
                alert('Error: ' + err.message);
            } finally {
                submitBtn.disabled = false;
                submitBtn.innerText = '🚀 Upload Media & Publish';
            }
        }

        async function handleAddCategory(e) {
            e.preventDefault();
            await fetch('/api/categories', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ name: document.getElementById('c-name').value, nameTamil: document.getElementById('c-nameTamil').value, icon: document.getElementById('c-icon').value, isActive: true })
            });
            document.getElementById('catForm').reset();
            loadAllData();
        }

        async function deletePost(id) { if (confirm('Delete?')) { await fetch('/api/posts/' + id, { method: 'DELETE' }); loadAllData(); } }
        async function deleteCat(id) { if (confirm('Delete?')) { await fetch('/api/categories/' + id, { method: 'DELETE' }); loadAllData(); } }
        async function verifyOrder(id) { await fetch('/api/orders/' + id + '/status', { method: 'PATCH', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ status: 'Completed' }) }); loadAllData(); }

                async function toggleAdmin(id, makeAdmin) {
            try {
                const res = await fetch(`/admin/api/users/${id}/toggle-admin`, {
                    method: 'PATCH',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ isAdmin: makeAdmin })
                });
                const data = await res.json();
                if (data.success) {
                    alert('✅ Admin status updated successfully!');
                    loadAllData();
                } else {
                    alert('Failed: ' + (data.message || 'Unknown error'));
                }
            } catch (err) {
                alert('Error: ' + err.message);
            }
        }

        async function updateUpi(id) {
            const upiInput = document.getElementById(`upi-${id}`);
            const upiId = upiInput ? upiInput.value.trim() : '';
            try {
                const res = await fetch(`/admin/api/users/${id}/upi`, {
                    method: 'PATCH',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ upiId: upiId })
                });
                const data = await res.json();
                if (data.success) {
                    alert('✅ Vendor UPI ID saved!');
                    loadAllData();
                } else {
                    alert('Failed to save UPI.');
                }
            } catch (err) {
                alert('Error: ' + err.message);
            }
        }
        window.onload = loadAllData;
    </script>
    <!-- MANAGEMENT MODAL -->
    <div id=""manageModal"" style=""display:none; position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.6); z-index:1000; justify-content:center; align-items:center;"">
        <div style=""background:white; padding:24px; border-radius:12px; width:400px; max-width:90%; box-shadow:0 10px 25px rgba(0,0,0,0.2);"">
            <h3 id=""modalTitle"" style=""margin-bottom:15px; color:#1e1b4b;"">⚙️ Manage Resident</h3>
            <input type=""hidden"" id=""modalUserId"">
            
            <div class=""form-group"" style=""margin-bottom:15px;"">
                <label>Vendor UPI ID (for direct WhatsApp checkout)</label>
                <input type=""text"" id=""modalUpiInput"" placeholder=""e.g. 9345867601@paytm"" style=""width:100%; padding:8px; border:1px solid #cbd5e1; border-radius:6px;"">
            </div>

            <div class=""form-group"" style=""margin-bottom:20px; display:flex; align-items:center; gap:10px;"">
                <input type=""checkbox"" id=""modalAdminCheck"" style=""width:20px; height:20px;"">
                <label for=""modalAdminCheck"" style=""margin-bottom:0; cursor:pointer;"">Grant Admin Privileges (Can post & manage items)</label>
            </div>

            <div style=""display:flex; justify-content:flex-end; gap:10px;"">
                <button onclick=""closeManageModal()"" class=""btn-danger"" style=""background:#64748b;"">Cancel</button>
                <button onclick=""saveResidentChanges()"" class=""btn-primary"">Save Changes</button>
            </div>
        </div>
    </div>

    <script>
        function openManageModal(id, name, isAdmin, upi) {
            document.getElementById('modalUserId').value = id;
            document.getElementById('modalTitle').innerText = '⚙️ Manage: ' + name;
            document.getElementById('modalUpiInput').value = upi && upi !== 'undefined' ? upi : '';
            document.getElementById('modalAdminCheck').checked = isAdmin;
            document.getElementById('manageModal').style.display = 'flex';
        }

        function closeManageModal() {
            document.getElementById('manageModal').style.display = 'none';
        }

        async function saveResidentChanges() {
            const id = document.getElementById('modalUserId').value;
            const upiId = document.getElementById('modalUpiInput').value.trim();
            const makeAdmin = document.getElementById('modalAdminCheck').checked;

            try {
                // 1. Update Admin Status
                const adminRes = await fetch(`/admin/api/users/${id}/toggle-admin`, {
                    method: 'PATCH',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ isAdmin: makeAdmin })
                });

                // 2. Update UPI ID
                const upiRes = await fetch(`/admin/api/users/${id}/upi`, {
                    method: 'PATCH',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ upiId: upiId })
                });

                if (adminRes.ok && upiRes.ok) {
                    alert('✅ Resident updated successfully!');
                    closeManageModal();
                    loadAllData();
                } else {
                    alert('⚠️ Failed to save some changes.');
                }
            } catch (err) {
                alert('Error: ' + err.message);
            }
        }
    </script>
</body>
</html>";

        return new ContentResult { ContentType = "text/html", Content = html };
    }
}