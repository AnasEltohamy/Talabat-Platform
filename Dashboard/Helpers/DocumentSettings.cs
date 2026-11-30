namespace Dashboard.Helpers
{
    public static class DocumentSettings
    {
        // Saves the file in folderPath with a unique name and returns the file name
        public static string UploadFile(IFormFile file, string folderPath)
        {
            Directory.CreateDirectory(folderPath);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            var filePath = Path.Combine(folderPath, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            file.CopyTo(stream);

            return fileName;
        }

        // Deletes only files uploaded by the dashboard (their name is a GUID).
        // The seed images that come with the project are never deleted.
        public static void DeleteFile(string fileName, string folderPath)
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(fileName), out _))
                return;

            var filePath = Path.Combine(folderPath, fileName);
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
    }
}