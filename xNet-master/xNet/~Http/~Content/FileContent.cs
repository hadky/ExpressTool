using System;
using System.IO;

namespace xNet
{
   
    public class FileContent : StreamContent
    {
           public FileContent(string pathToContent, int bufferSize = 32768)
        {
            #region Проверка параметров

            if (pathToContent == null)
            {
                throw new ArgumentNullException("pathToContent");
            }

            if (pathToContent.Length == 0)
            {
                throw ExceptionHelper.EmptyString("pathToContent");
            }

            if (bufferSize < 1)
            {
                throw ExceptionHelper.CanNotBeLess("bufferSize", 1);
            }

            #endregion

            _content = new FileStream(pathToContent, FileMode.Open, FileAccess.Read);
            _bufferSize = bufferSize;
            _initialStreamPosition = 0;

            _contentType = Http.DetermineMediaType(Path.GetExtension(pathToContent));
        }
    }
}